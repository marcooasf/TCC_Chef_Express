using ChefExpress.Domain.Professionals;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>A day already in a test profile's agenda: offered periods and the booked ones.</summary>
internal sealed record AgendaDay(DateOnly Date, DayPeriods Booked = DayPeriods.None, DayPeriods Periods = DayPeriods.All);

/// <summary>A day and some periods: periods to offer (<see cref="AgendaPlan.ToSetPeriods"/>) or to book (<see cref="AgendaPlan.ToBook"/>).</summary>
internal sealed record PeriodChange(DateOnly Date, DayPeriods Periods);

/// <summary>Changes that bring a test profile's agenda back to the seed, counted from today.</summary>
internal sealed record AgendaPlan(
    IReadOnlyList<AgendaDay> ToAdd,
    IReadOnlyList<PeriodChange> ToBook,
    IReadOnlyList<DateOnly> ToRemove,
    IReadOnlyList<PeriodChange> ToSetPeriods)
{
    public bool IsEmpty => ToAdd.Count == 0 && ToBook.Count == 0 && ToRemove.Count == 0 && ToSetPeriods.Count == 0;
}

/// <summary>
/// Keeps the test agendas relative to "today" on every start, so the scenarios never go stale
/// ("free in 7 days", "booked on the shared day", "only past dates").
/// Safe for data created while testing: days with a booked period and past days are never removed, and a
/// period is never un-booked or taken out of the offered periods. Only free future days that the seed does
/// not list are dropped. Apply the changes in this order: remove, set periods, book, add.
/// </summary>
internal static class SeedAgenda
{
    public static AgendaPlan Plan(IEnumerable<AgendaDay> current, IEnumerable<SeedDate> seed, DateOnly today)
    {
        var days = current.ToDictionary(d => d.Date);
        var seedDays = seed.ToDictionary(d => today.AddDays(d.DaysFromToday));

        var toAdd = seedDays
            .Where(s => !days.ContainsKey(s.Key))
            .Select(s => new AgendaDay(s.Key, s.Value.Booked, s.Value.Periods))
            .OrderBy(d => d.Date)
            .ToList();

        // Offer the seed periods, but keep every booked period (also those booked while testing).
        var toSetPeriods = seedDays
            .Where(s => days.TryGetValue(s.Key, out var day) && day.Periods != (s.Value.Periods | day.Booked))
            .Select(s => new PeriodChange(s.Key, s.Value.Periods | days[s.Key].Booked))
            .OrderBy(c => c.Date)
            .ToList();

        // Book what the seed wants booked and is not yet.
        var toBook = seedDays
            .Where(s => days.TryGetValue(s.Key, out var day) && (s.Value.Booked & ~day.Booked) != DayPeriods.None)
            .Select(s => new PeriodChange(s.Key, s.Value.Booked & ~days[s.Key].Booked))
            .OrderBy(c => c.Date)
            .ToList();

        var toRemove = days.Values
            .Where(d => d.Booked == DayPeriods.None && d.Date >= today && !seedDays.ContainsKey(d.Date))
            .Select(d => d.Date)
            .Order()
            .ToList();

        return new AgendaPlan(toAdd, toBook, toRemove, toSetPeriods);
    }
}
