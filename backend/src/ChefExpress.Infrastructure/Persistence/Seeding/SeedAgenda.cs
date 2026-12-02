namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>A day already in a test profile's agenda.</summary>
internal sealed record AgendaDay(DateOnly Date, bool Booked);

/// <summary>Changes that bring a test profile's agenda back to the seed, counted from today.</summary>
internal sealed record AgendaPlan(
    IReadOnlyList<AgendaDay> ToAdd,
    IReadOnlyList<DateOnly> ToBook,
    IReadOnlyList<DateOnly> ToRemove)
{
    public bool IsEmpty => ToAdd.Count == 0 && ToBook.Count == 0 && ToRemove.Count == 0;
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
        var existing = current.ToDictionary(d => d.Date, d => d.Booked);
        var wanted = seed.ToDictionary(d => today.AddDays(d.DaysFromToday), d => d.Booked);

        var toAdd = wanted
            .Where(w => !existing.ContainsKey(w.Key))
            .Select(w => new AgendaDay(w.Key, w.Value))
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

        return new AgendaPlan(toAdd, toBook, toRemove);
    }
}
