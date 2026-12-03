using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyAgenda;

/// <summary>Body of <c>PUT /api/professionals/me/available-dates/{date}</c>. The date comes from the route.</summary>
public sealed record SetAvailableDateRequest(IReadOnlyList<DayPeriods>? Periods);

/// <summary>A day of the professional's agenda. Booked days are shown but cannot change.</summary>
public sealed record AvailableDateResponse(DateOnly Date, IReadOnlyList<DayPeriods> Periods, bool IsBooked)
{
    public static AvailableDateResponse From(AvailableDate day) =>
        new(day.Date, day.Periods.Split(), day.IsBooked);
}
