using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Common;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>
/// Creates the <see cref="DevSeedData"/> accounts that are missing and moves the agendas of the
/// existing ones to today (<see cref="SeedAgenda"/>). Safe to run on every start.
/// Description, base price and skills have no domain methods yet (task 6), so they are set through EF.
/// </summary>
internal sealed class DevDataSeeder(AppDbContext db, IPasswordHasher passwordHasher, TimeProvider clock, ILogger<DevDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today(); // Brasília time, same "today" as the search
        var created = await CreateMissingAccountsAsync(today, cancellationToken);
        var refreshed = await RefreshAgendasAsync(today, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        if (created > 0)
            logger.LogInformation("Development seed: created {Count} test account(s) (password: {Password}).",
                created, DevSeedData.Password);
        if (refreshed > 0)
            logger.LogInformation("Development seed: refreshed the agenda/photo of {Count} test profile(s) for {Today}.",
                refreshed, today);
    }

    private async Task<int> CreateMissingAccountsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var emails = DevSeedData.Accounts.Select(a => a.Email).ToList();
        var existing = await db.Users.Where(u => emails.Contains(u.Email)).Select(u => u.Email).ToListAsync(cancellationToken);
        var missing = DevSeedData.Accounts.Where(a => !existing.Contains(a.Email)).ToList();
        if (missing.Count == 0)
            return 0;

        var skills = await db.Skills.ToDictionaryAsync(s => s.Id, cancellationToken);
        var passwordHash = passwordHasher.Hash(DevSeedData.Password);

        foreach (var account in missing)
        {
            var user = User.Create(account.Name, account.Email, passwordHash, account.Role);
            db.Users.Add(user);
            if (account.Profile is { } data && user.ProfessionalProfile is { } profile)
                Fill(profile, data, skills, today);
        }

        return missing.Count;
    }

    /// <summary>Accounts created on an earlier day: bring their agenda back to the seed, relative to today.</summary>
    private async Task<int> RefreshAgendasAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var seedByEmail = DevSeedData.Accounts
            .Where(a => a.Profile is not null)
            .ToDictionary(a => a.Email, a => a.Profile!);
        var emails = seedByEmail.Keys.ToList();

        var profiles = await db.ProfessionalProfiles
            .Include(p => p.User)
            .Include(p => p.AvailableDates)
            .Where(p => emails.Contains(p.User.Email))
            .ToListAsync(cancellationToken);

        var refreshed = 0;
        foreach (var profile in profiles)
        {
            var seed = seedByEmail[profile.User.Email];
            // Photo added to the seed after the account was created.
            var photoChanged = profile.PhotoUrl != seed.PhotoUrl;
            if (photoChanged)
                profile.SetPhotoUrl(seed.PhotoUrl);

            var current = profile.AvailableDates.Select(d => new AgendaDay(d.Date, d.BookedPeriods, d.Periods));
            var plan = SeedAgenda.Plan(current, seed.Dates, today);
            if (plan.IsEmpty && !photoChanged)
                continue;

            Apply(profile, plan);
            refreshed++;
        }

        return refreshed;
    }

    private void Apply(ProfessionalProfile profile, AgendaPlan plan)
    {
        foreach (var date in plan.ToRemove)
        {
            var day = profile.AvailableDates.First(d => d.Date == date);
            profile.AvailableDates.Remove(day);
            db.AvailableDates.Remove(day);
        }

        // Periods first: a period can only be booked once the day offers it.
        foreach (var change in plan.ToSetPeriods)
            profile.AvailableDates.First(d => d.Date == change.Date).SetPeriods(change.Periods);

        foreach (var change in plan.ToBook)
            profile.AvailableDates.First(d => d.Date == change.Date).Book(change.Periods);

        foreach (var day in plan.ToAdd)
        {
            var added = profile.AddAvailableDate(day.Date, day.Periods);
            if (day.Booked != DayPeriods.None)
                added.Book(day.Booked);
        }
    }

    private void Fill(ProfessionalProfile profile, SeedProfile data, Dictionary<int, Skill> skills, DateOnly today)
    {
        profile.UpdateAddress(data.City, data.State, data.Neighborhood);
        profile.SetPhotoUrl(data.PhotoUrl);
        if (data.Latitude is { } lat && data.Longitude is { } lon)
            profile.SetLocation(new GeoPoint(lat, lon));

        var entry = db.Entry(profile);
        entry.Property(p => p.Description).CurrentValue = data.Description;
        entry.Property(p => p.BasePrice).CurrentValue = data.BasePrice;

        foreach (var id in data.SkillIds)
            profile.Skills.Add(skills[id]);

        Apply(profile, SeedAgenda.Plan([], data.Dates, today));
    }
}
