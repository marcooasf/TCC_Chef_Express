using ChefExpress.Application.Abstractions.Geocoding;
using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals;
using ChefExpress.Application.Professionals.MyProfile;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Application;

public sealed class MyProfileServiceTests
{
    private static readonly Skill Barbecue = new(2, "Churrasco");
    private static readonly Skill Pastry = new(3, "Confeitaria");

    private readonly User _chef = User.Create("Ana", "ana@example.com", "hash", UserRole.Professional);
    private readonly FakeProfileRepository _profiles;
    private readonly FakeLocationService _location = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly MyProfileService _service;

    public MyProfileServiceTests()
    {
        _profiles = new FakeProfileRepository(_chef.ProfessionalProfile!, [Barbecue, Pastry]);
        _service = new MyProfileService(_profiles, _location, _unitOfWork);
    }

    private static UpdateMyProfileRequest ValidRequest(params int[] skillIds) =>
        new("Churrasco pra festas", 150m, "Recife", "pe", "Boa Viagem", skillIds.Length > 0 ? skillIds : [2]);

    [Fact]
    public async Task Get_returns_the_empty_profile_of_a_new_professional()
    {
        var result = await _service.GetAsync(_chef.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana", result.Value.Name);
        Assert.False(result.Value.IsComplete);
        Assert.Empty(result.Value.Skills);
    }

    [Fact]
    public async Task Get_for_a_user_without_profile_is_not_found()
    {
        var result = await _service.GetAsync(Guid.NewGuid());

        Assert.Equal(ProfessionalErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Update_saves_everything_and_completes_the_profile()
    {
        var result = await _service.UpdateAsync(_chef.Id, ValidRequest(3, 2, 2));

        Assert.True(result.IsSuccess);
        var profile = result.Value;
        Assert.Equal("Churrasco pra festas", profile.Description);
        Assert.Equal(150m, profile.BasePrice);
        Assert.Equal(("Recife", "PE", "Boa Viagem"), (profile.City, profile.State, profile.Neighborhood));
        Assert.Equal(["Churrasco", "Confeitaria"], profile.Skills.Select(s => s.Name));
        Assert.True(profile.IsComplete);
        Assert.True(profile.HasLocation);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Same_address_does_not_call_the_map_service_again()
    {
        await _service.UpdateAsync(_chef.Id, ValidRequest());
        await _service.UpdateAsync(_chef.Id, ValidRequest() with { BasePrice = 200m });

        Assert.Equal(1, _location.Calls);
    }

    [Fact]
    public async Task Map_failure_still_saves_the_profile()
    {
        _location.Fail = true;

        var result = await _service.UpdateAsync(_chef.Id, ValidRequest());

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.HasLocation);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Unknown_skill_is_a_validation_error_and_nothing_is_saved()
    {
        var result = await _service.UpdateAsync(_chef.Id, ValidRequest(2, 99));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("skillIds", result.Error.Details!.Keys);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Invalid_form_lists_every_problem_in_portuguese()
    {
        var result = await _service.UpdateAsync(_chef.Id, new UpdateMyProfileRequest(null, 0m, " ", "XX", null, []));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(["basePrice", "city", "description", "skillIds", "state"], result.Error.Details!.Keys.Order());
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(10_000.01)]
    [InlineData(99.999)]
    public async Task Price_too_high_or_with_more_than_two_decimals_is_rejected(decimal price)
    {
        var result = await _service.UpdateAsync(_chef.Id, ValidRequest() with { BasePrice = price });

        Assert.Contains("basePrice", result.Error!.Details!.Keys);
    }

    private sealed class FakeProfileRepository(ProfessionalProfile profile, IReadOnlyList<Skill> skills)
        : IProfessionalProfileRepository
    {
        public Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile.UserId == userId ? profile : null);

        public Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Skill>>([.. skills.Where(s => ids.Contains(s.Id))]);

        public Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
            GetByUserIdAsync(userId, cancellationToken);

        public Task<ProfessionalProfile?> GetWithAgendaByIdAsync(Guid profileId, DateOnly from, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile.Id == profileId ? profile : null);
    }

    private sealed class FakeLocationService : IProfileLocationService
    {
        public bool Fail { get; set; }
        public int Calls { get; private set; }

        public Task<Result<GeocodedPlace>> RefreshLocationAsync(ProfessionalProfile profile, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Fail)
            {
                profile.ClearLocation();
                return Task.FromResult<Result<GeocodedPlace>>(GeocodingErrors.Unavailable);
            }

            var point = new GeoPoint(-8.119, -34.905);
            profile.SetLocation(point);
            return Task.FromResult<Result<GeocodedPlace>>(new GeocodedPlace(point, GeocodingPrecision.Neighborhood, "Boa Viagem"));
        }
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
}
