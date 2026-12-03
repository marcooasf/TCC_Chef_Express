using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals;
using ChefExpress.Application.Professionals.MyAgenda;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Application;

public sealed class MyAgendaServiceTests
{
    // Noon of 2026-11-30 in Brasília (15:00 UTC).
    private static readonly DateOnly Today = new(2026, 11, 30);
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 11, 30, 15, 0, 0, TimeSpan.Zero));

    private readonly User _chef = User.Create("Ana", "ana@example.com", "hash", UserRole.Professional);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly MyAgendaService _service;

    public MyAgendaServiceTests()
    {
        _service = new MyAgendaService(new FakeProfileRepository(Profile), _unitOfWork, Clock);
    }

    private ProfessionalProfile Profile => _chef.ProfessionalProfile!;

    private static SetAvailableDateRequest Periods(params DayPeriods[] periods) => new(periods);

    [Fact]
    public async Task List_returns_days_in_date_order_with_booked_periods_marked()
    {
        Profile.SetAvailableDate(Today.AddDays(5), DayPeriods.Evening);
        Profile.SetAvailableDate(Today.AddDays(2), DayPeriods.All).Book(DayPeriods.Morning);

        var result = await _service.ListAsync(_chef.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [
                new AvailableDateResponse(Today.AddDays(2), [DayPeriods.Morning, DayPeriods.Afternoon, DayPeriods.Evening], [DayPeriods.Morning]),
                new AvailableDateResponse(Today.AddDays(5), [DayPeriods.Evening], []),
            ],
            result.Value,
            new AvailableDateComparer());
    }

    [Fact]
    public async Task List_for_a_user_without_profile_is_not_found()
    {
        var result = await _service.ListAsync(Guid.NewGuid());

        Assert.Equal(ProfessionalErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Set_adds_a_day_and_saves()
    {
        var result = await _service.SetAsync(_chef.Id, Today.AddDays(3), Periods(DayPeriods.Evening, DayPeriods.Morning));

        Assert.True(result.IsSuccess);
        Assert.Equal([DayPeriods.Morning, DayPeriods.Evening], result.Value.Periods);
        Assert.Empty(result.Value.BookedPeriods);
        Assert.Single(Profile.AvailableDates);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Set_twice_changes_the_periods_without_a_second_day()
    {
        await _service.SetAsync(_chef.Id, Today.AddDays(3), Periods(DayPeriods.Morning));
        var result = await _service.SetAsync(_chef.Id, Today.AddDays(3), Periods(DayPeriods.Afternoon, DayPeriods.Afternoon));

        Assert.Equal([DayPeriods.Afternoon], result.Value.Periods);
        Assert.Single(Profile.AvailableDates);
    }

    [Fact]
    public async Task Today_is_accepted()
    {
        var result = await _service.SetAsync(_chef.Id, Today, Periods(DayPeriods.Evening));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Past_date_is_a_validation_error()
    {
        var result = await _service.SetAsync(_chef.Id, Today.AddDays(-1), Periods(DayPeriods.Evening));

        Assert.Equal(["Essa data já passou. Escolha um dia de hoje em diante."], result.Error!.Details!["date"]);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Date_after_six_months_is_a_validation_error()
    {
        var lastDay = new DateOnly(2027, 5, 30);

        var onTheLimit = await _service.SetAsync(_chef.Id, lastDay, Periods(DayPeriods.Evening));
        var afterIt = await _service.SetAsync(_chef.Id, lastDay.AddDays(1), Periods(DayPeriods.Evening));

        Assert.True(onTheLimit.IsSuccess);
        Assert.Equal(["A agenda pode ser aberta até 6 meses à frente (até 30/05/2027)."], afterIt.Error!.Details!["date"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(new DayPeriods[0])]
    [InlineData(new[] { DayPeriods.All })]
    [InlineData(new[] { DayPeriods.Morning, (DayPeriods)8 })]
    public async Task Missing_or_invalid_periods_are_validation_errors(DayPeriods[]? periods)
    {
        var result = await _service.SetAsync(_chef.Id, Today.AddDays(1), new SetAvailableDateRequest(periods));

        Assert.Equal(["periods"], result.Error!.Details!.Keys);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Free_periods_of_a_day_with_a_booking_can_change()
    {
        Profile.SetAvailableDate(Today.AddDays(2), DayPeriods.All).Book(DayPeriods.Morning);

        var result = await _service.SetAsync(_chef.Id, Today.AddDays(2), Periods(DayPeriods.Morning, DayPeriods.Evening));

        Assert.Equal([DayPeriods.Morning, DayPeriods.Evening], result.Value.Periods);
        Assert.Equal([DayPeriods.Morning], result.Value.BookedPeriods);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Booked_periods_cannot_be_taken_out()
    {
        Profile.SetAvailableDate(Today.AddDays(2), DayPeriods.All).Book(DayPeriods.Morning | DayPeriods.Evening);

        var one = await _service.SetAsync(_chef.Id, Today.AddDays(2), Periods(DayPeriods.Evening, DayPeriods.Afternoon));
        var two = await _service.SetAsync(_chef.Id, Today.AddDays(2), Periods(DayPeriods.Afternoon));

        Assert.Equal((ErrorType.Conflict, "Agenda.PeriodBooked"), (one.Error!.Type, one.Error.Code));
        Assert.Equal("A manhã já está reservada e não pode ser tirada.", one.Error.Message);
        Assert.Equal("A manhã e a noite já estão reservadas e não podem ser tiradas.", two.Error!.Message);
        Assert.Equal(DayPeriods.All, Profile.FindAvailableDate(Today.AddDays(2))!.Periods);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Remove_takes_the_day_out()
    {
        Profile.SetAvailableDate(Today.AddDays(2), DayPeriods.All);

        var error = await _service.RemoveAsync(_chef.Id, Today.AddDays(2));

        Assert.Null(error);
        Assert.Empty(Profile.AvailableDates);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Removing_a_day_not_in_the_agenda_is_not_found()
    {
        var error = await _service.RemoveAsync(_chef.Id, Today.AddDays(2));

        Assert.Equal(AgendaErrors.DateNotFound, error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Day_with_a_booked_period_cannot_be_removed()
    {
        Profile.SetAvailableDate(Today.AddDays(2), DayPeriods.All).Book(DayPeriods.Afternoon);

        var error = await _service.RemoveAsync(_chef.Id, Today.AddDays(2));

        Assert.Equal(AgendaErrors.DateBooked, error);
        Assert.Single(Profile.AvailableDates);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Removing_a_past_date_is_a_validation_error()
    {
        var error = await _service.RemoveAsync(_chef.Id, Today.AddDays(-1));

        Assert.Equal(ErrorType.Validation, error!.Type);
        Assert.Contains("date", error.Details!.Keys);
    }

    // Records with lists compare the lists by reference, so compare the content here.
    private sealed class AvailableDateComparer : IEqualityComparer<AvailableDateResponse>
    {
        public bool Equals(AvailableDateResponse? x, AvailableDateResponse? y) =>
            x is not null && y is not null &&
            x.Date == y.Date && x.BookedPeriods.SequenceEqual(y.BookedPeriods) && x.Periods.SequenceEqual(y.Periods);

        public int GetHashCode(AvailableDateResponse obj) => obj.Date.GetHashCode();
    }

    private sealed class FakeProfileRepository(ProfessionalProfile profile) : IProfessionalProfileRepository
    {
        public Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile.UserId == userId ? profile : null);

        public Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Skill>>([]);

        public Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
            GetByUserIdAsync(userId, cancellationToken);

        public Task<ProfessionalProfile?> GetWithAgendaByIdAsync(Guid profileId, DateOnly from, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile.Id == profileId ? profile : null);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
