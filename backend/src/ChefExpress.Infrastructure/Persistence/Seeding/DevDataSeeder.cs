using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>
/// Inserts the <see cref="DevSeedData"/> accounts that are missing (safe to run on every start).
/// Description, base price and skills have no domain methods yet (task 6), so they are set through EF.
/// </summary>
internal sealed class DevDataSeeder(AppDbContext db, IPasswordHasher passwordHasher, TimeProvider clock, ILogger<DevDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var emails = DevSeedData.Accounts.Select(a => a.Email).ToList();
        var existing = await db.Users.Where(u => emails.Contains(u.Email)).Select(u => u.Email).ToListAsync(cancellationToken);
        var missing = DevSeedData.Accounts.Where(a => !existing.Contains(a.Email)).ToList();
        if (missing.Count == 0)
            return;

        var skills = await db.Skills.ToDictionaryAsync(s => s.Id, cancellationToken);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var passwordHash = passwordHasher.Hash(DevSeedData.Password);

        foreach (var account in missing)
        {
            var user = User.Create(account.Name, account.Email, passwordHash, account.Role);
            db.Users.Add(user);
            if (account.Profile is { } data && user.ProfessionalProfile is { } profile)
                Fill(profile, data, skills, today);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Development seed: created {Count} test account(s) (password: {Password}).",
            missing.Count, DevSeedData.Password);
    }

    private void Fill(ProfessionalProfile profile, SeedProfile data, Dictionary<int, Skill> skills, DateOnly today)
    {
        profile.UpdateAddress(data.City, data.State, data.Neighborhood);
        if (data.Latitude is { } lat && data.Longitude is { } lon)
            profile.SetLocation(new GeoPoint(lat, lon));

        var entry = db.Entry(profile);
        entry.Property(p => p.Description).CurrentValue = data.Description;
        entry.Property(p => p.BasePrice).CurrentValue = data.BasePrice;

        foreach (var id in data.SkillIds)
            profile.Skills.Add(skills[id]);

        foreach (var date in data.Dates)
        {
            var available = profile.AddAvailableDate(today.AddDays(date.DaysFromToday));
            if (date.Booked)
                available.Book();
        }
    }
}
