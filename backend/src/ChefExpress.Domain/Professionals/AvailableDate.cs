using ChefExpress.Domain.Common;

namespace ChefExpress.Domain.Professionals;

/// <summary>
/// A day on which the professional is free, with the <see cref="Periods"/> of that day they can work
/// (no exact times, see "Risco 2" in the planning doc). <see cref="IsBooked"/> becomes true once a simulated payment confirms an order for that day.
/// </summary>
public sealed class AvailableDate : Entity
{
    public Guid ProfessionalProfileId { get; private set; }
    public DateOnly Date { get; private set; }
    public bool IsBooked { get; private set; }
    public DayPeriods Periods { get; private set; } = DayPeriods.All;

    private AvailableDate() { } // EF Core

    internal AvailableDate(Guid professionalProfileId, DateOnly date, DayPeriods periods)
    {
        ProfessionalProfileId = professionalProfileId;
        Date = date;
        SetPeriods(periods);
    }

    public void SetPeriods(DayPeriods periods)
    {
        if (!periods.IsValid())
            throw new ArgumentException($"'{periods}' is not a valid set of periods.", nameof(periods));
        Periods = periods;
    }

    public void Book()
    {
        if (IsBooked)
            throw new InvalidOperationException($"Date {Date} is already booked.");
        IsBooked = true;
    }
}
