using ChefExpress.Domain.Professionals;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>A day already in a test profile's agenda.</summary>
internal sealed record AgendaDay(DateOnly Date, bool Booked, DayPeriods Periods = DayPeriods.All);

/// <summary>An existing seed day whose free periods differ from the seed.</summary>
internal sealed record PeriodChange(DateOnly Date, DayPeriods Periods);

/// <summary>Changes that bring a test profile's agenda back to the seed, counted from today.</summary>
internal sealed record AgendaPlan(
    IReadOnlyList<AgendaDay> ToAdd,
    IReadOnlyList<DateOnly> ToBook,
    IReadOnlyList<DateOnly> ToRemove,
    IReadOnlyList<PeriodChange> ToSetPeriods)
{
    public bool IsEmpty => ToAdd.Count == 0 && ToBook.Count == 0 && ToRemove.Count == 0 && ToSetPeriods.Count == 0;
}

/// <summary>
/// Keeps the test agendas relative to "today" on every start, so the scenarios never go stale
/// ("free in 7 days", "booked on the shared day", "only past dates").
/// Safe for data created while testing: booked days and past days are never removed, and a day
/// is never un-booked. Only free future days that the seed does not list are dropped.
/// </summary>
internal static class SeedAgenda
{
    public static AgendaPlan Plan(IEnumerable<AgendaDay> current, IEnumerable<SeedDate> seed, DateOnly today)
    {
        var days = current.ToDictionary(d => d.Date);
        var existing = days.ToDictionary(d => d.Key, d => d.Value.Booked);
        var seedDays = seed.ToDictionary(d => today.AddDays(d.DaysFromToday));
        var wanted = seedDays.ToDictionary(d => d.Key, d => d.Value.Booked);

        var toAdd = wanted
            .Where(w => !existing.ContainsKey(w.Key))
            .Select(w => new AgendaDay(w.Key, w.Value, seedDays[w.Key].Periods))
            .OrderBy(d => d.Date)
            .ToList();

        var toBook = wanted
            .Where(w => w.Value && existing.TryGetValue(w.Key, out var booked) && !booked)
            .Select(w => w.Key)
            .Order()
            .ToList();

        var toRemove = existing
            .Where(e => !e.Value && e.Key >= today && !wanted.ContainsKey(e.Key))
            .Select(e => e.Key)
            .Order()
            .ToList();

        var toSetPeriods = seedDays
            .Where(w => days.TryGetValue(w.Key, out var day) && day.Periods != w.Value.Periods)
            .Select(w => new PeriodChange(w.Key, w.Value.Periods))
            .OrderBy(c => c.Date)
            .ToList();

        return new AgendaPlan(toAdd, toBook, toRemove, toSetPeriods);
    }
}
