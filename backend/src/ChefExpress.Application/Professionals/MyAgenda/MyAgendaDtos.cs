using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyAgenda;

/// <summary>Body of <c>PUT /api/professionals/me/available-dates/{date}</c>. The date comes from the route.</summary>
public sealed record SetAvailableDateRequest(IReadOnlyList<DayPeriods>? Periods);

/// <summary>
/// A day of the professional's agenda. <paramref name="Periods"/> are all the periods offered (booked ones included);
/// <paramref name="BookedPeriods"/> are the ones already paid for, which cannot be taken out.
/// </summary>
public sealed record AvailableDateResponse(DateOnly Date, IReadOnlyList<DayPeriods> Periods, IReadOnlyList<DayPeriods> BookedPeriods)
{
    public static AvailableDateResponse From(AvailableDate day) =>
        new(day.Date, day.Periods.Split(), day.BookedPeriods.Split());
}
