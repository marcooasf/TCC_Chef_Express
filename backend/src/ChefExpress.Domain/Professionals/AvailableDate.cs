using ChefExpress.Domain.Common;

namespace ChefExpress.Domain.Professionals;

/// <summary>
/// A day on which the professional works, with the <see cref="Periods"/> they offer
/// (no exact times, see "Risco 2" in the planning doc). A simulated payment books one period of the day
/// (<see cref="BookedPeriods"/>); the other periods stay free for other orders.
/// <see cref="BookedPeriods"/> is always part of <see cref="Periods"/>.
/// </summary>
public sealed class AvailableDate : Entity
{
    public Guid ProfessionalProfileId { get; private set; }
    public DateOnly Date { get; private set; }

    /// <summary>Periods the professional offers on this day, booked ones included.</summary>
    public DayPeriods Periods { get; private set; } = DayPeriods.All;

    /// <summary>Periods already paid for (always inside <see cref="Periods"/>).</summary>
    public DayPeriods BookedPeriods { get; private set; }

    /// <summary>Periods still free: offered and not booked.</summary>
    public DayPeriods FreePeriods => Periods & ~BookedPeriods;

    public bool HasBookings => BookedPeriods != DayPeriods.None;

    public bool IsFullyBooked => FreePeriods == DayPeriods.None;

    private AvailableDate() { } // EF Core

    internal AvailableDate(Guid professionalProfileId, DateOnly date, DayPeriods periods)
    {
        ProfessionalProfileId = professionalProfileId;
        Date = date;
        SetPeriods(periods);
    }

    /// <summary>Changes the offered periods. Booked periods cannot be taken out.</summary>
    public void SetPeriods(DayPeriods periods)
    {
        if (!periods.IsValid())
            throw new ArgumentException($"'{periods}' is not a valid set of periods.", nameof(periods));
        if ((BookedPeriods & ~periods) != DayPeriods.None)
            throw new InvalidOperationException($"Booked periods ({BookedPeriods}) cannot be removed from {Date}.");
        Periods = periods;
    }

    /// <summary>Books free periods (task 15 books one: the order's period).</summary>
    public void Book(DayPeriods periods)
    {
        if (!periods.IsValid())
            throw new ArgumentException($"'{periods}' is not a valid set of periods.", nameof(periods));
        if ((periods & ~FreePeriods) != DayPeriods.None)
            throw new InvalidOperationException($"{periods} is not free on {Date}.");
        BookedPeriods |= periods;
    }
}
