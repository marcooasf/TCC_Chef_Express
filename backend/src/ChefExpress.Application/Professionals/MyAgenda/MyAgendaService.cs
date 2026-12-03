using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyAgenda;

internal sealed class MyAgendaService(
    IProfessionalProfileRepository profiles,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IMyAgendaService
{
    public async Task<Result<IReadOnlyList<AvailableDateResponse>>> ListAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await profiles.GetWithAgendaByUserIdAsync(userId, clock.Today(), cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        return profile.AvailableDates
            .OrderBy(d => d.Date)
            .Select(AvailableDateResponse.From)
            .ToList();
    }

    public async Task<Result<AvailableDateResponse>> SetAsync(
        Guid userId, DateOnly date, SetAvailableDateRequest request, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();

        var errors = MyAgendaValidator.ValidateSet(date, request, today);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var profile = await profiles.GetWithAgendaByUserIdAsync(userId, today, cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        var periods = request.Periods!.Aggregate(DayPeriods.None, (all, period) => all | period);

        // Booked periods must stay: answer 409 in Portuguese before reaching the Domain guard (which throws).
        var removed = (profile.FindAvailableDate(date)?.BookedPeriods ?? DayPeriods.None) & ~periods;
        if (removed != DayPeriods.None)
            return AgendaErrors.PeriodBooked(removed);

        var day = profile.SetAvailableDate(date, periods);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AvailableDateResponse.From(day);
    }

    public async Task<Error?> RemoveAsync(Guid userId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();

        var errors = MyAgendaValidator.ValidateRemove(date, today);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var profile = await profiles.GetWithAgendaByUserIdAsync(userId, today, cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        if (profile.FindAvailableDate(date) is { HasBookings: true })
            return AgendaErrors.DateBooked;

        if (!profile.RemoveAvailableDate(date))
            return AgendaErrors.DateNotFound;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return null;
    }
}
