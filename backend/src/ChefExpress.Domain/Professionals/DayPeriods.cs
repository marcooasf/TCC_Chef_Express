namespace ChefExpress.Domain.Professionals;

/// <summary>
/// Parts of a free day the professional can work. The agenda is still day-based (Risco 2): a period is a
/// coarse slot, not an exact time range, which keeps the model simple and still answers "dinner or lunch?".
/// Stored as flags in one column of <see cref="AvailableDate"/>.
/// </summary>
[Flags]
public enum DayPeriods : byte
{
    None = 0,
    /// <summary>Manhã (até 12h).</summary>
    Morning = 1,
    /// <summary>Tarde (12h–18h).</summary>
    Afternoon = 2,
    /// <summary>Noite (a partir das 18h).</summary>
    Evening = 4,
    All = Morning | Afternoon | Evening,
}

public static class DayPeriodsExtensions
{
    private static readonly DayPeriods[] Single = [DayPeriods.Morning, DayPeriods.Afternoon, DayPeriods.Evening];

    /// <summary>At least one period, and nothing outside <see cref="DayPeriods.All"/>.</summary>
    public static bool IsValid(this DayPeriods periods) =>
        periods != DayPeriods.None && (periods & ~DayPeriods.All) == 0;

    /// <summary>The single periods in day order (Morning, Afternoon, Evening), for API responses.</summary>
    public static IReadOnlyList<DayPeriods> Split(this DayPeriods periods) =>
        Single.Where(p => (periods & p) == p).ToArray();
}
