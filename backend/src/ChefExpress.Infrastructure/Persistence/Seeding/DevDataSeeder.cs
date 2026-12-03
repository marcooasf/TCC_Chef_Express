using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Common;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>
/// Creates the <see cref="DevSeedData"/> accounts that are missing and moves the agendas of the
/// existing ones to today (<see cref="SeedAgenda"/>), then adds the demo orders (<see cref="DevSeedOrders"/>).
/// Safe to run on every start.
/// Description, base price and skills have no domain methods yet (task 6), so they are set through EF.
/// </summary>
internal sealed class DevDataSeeder(
    AppDbContext db, IPasswordHasher passwordHasher, ServiceFeeRule feeRule, TimeProvider clock, ILogger<DevDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today(); // Brasília time, same "today" as the search
        var created = await CreateMissingAccountsAsync(today, cancellationToken);
        var refreshed = await RefreshAgendasAsync(today, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        // After saving: the demo orders need the accounts in the database.
        var (history, todayOrder) = await SeedDemoOrdersAsync(today, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        if (history > 0)
            logger.LogInformation("Development seed: created {Count} completed and reviewed demo order(s).", history);
        if (todayOrder)
            logger.LogInformation("Development seed: created today's paid demo order (Carla and Ana).");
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

    /// <summary>
    /// The demo orders: the reviewed history (once per chef without reviews) and today's paid order (once a day).
    /// Every step goes through the domain, with the "today" of the time it happened.
    /// </summary>
    private async Task<(int History, bool Today)> SeedDemoOrdersAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var emails = DevSeedOrders.History.SelectMany(o => new[] { o.ClientEmail, o.ChefEmail })
            .Concat([DevSeedOrders.Today.ClientEmail, DevSeedOrders.Today.ChefEmail])
            .Distinct().ToList();
        var users = await db.Users
            .Include(u => u.ProfessionalProfile).ThenInclude(p => p!.AvailableDates)
            .Where(u => emails.Contains(u.Email))
            .AsSplitQuery()
            .ToDictionaryAsync(u => u.Email, cancellationToken);
        if (users.Count < emails.Count)
            return (0, false); // an account is missing (renamed seed?): skip the demo orders

        var reviewedChefs = await db.Reviews.Select(r => r.ProfessionalProfileId).Distinct().ToListAsync(cancellationToken);
        var history = 0;
        foreach (var seed in DevSeedOrders.History)
        {
            var chef = users[seed.ChefEmail].ProfessionalProfile!;
            if (reviewedChefs.Contains(chef.Id))
                continue;

            var date = today.AddDays(-seed.DaysAgo);
            var then = date.AddDays(-7); // ordered a week before
            var order = PaidOrder(users[seed.ClientEmail], chef, date, seed.Period, seed.Type, seed.Mode, seed.Guests,
                seed.Description, seed.Hours, seed.IngredientsCost, seed.Included, then);
            order.MarkDelivered(date);
            order.Complete();
            order.AddReview(seed.Rating, seed.Comment);
            db.Orders.Add(order);
            history++;
        }

        var t = DevSeedOrders.Today;
        var client = users[t.ClientEmail];
        var todayChef = users[t.ChefEmail].ProfessionalProfile!;
        var hasToday = await db.Orders.AnyAsync(o => o.ClientId == client.Id && o.ProfessionalProfileId == todayChef.Id
            && o.Date == today && (o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Delivered
                || o.Status == OrderStatus.Completed), cancellationToken);
        if (hasToday || todayChef.FindAvailableDate(today) is { } day && day.BookedPeriods.HasFlag(t.Period))
            return (history, false);

        var todayOrder = Order.Create(client, todayChef, OpenDay(todayChef, today, t.Period), t.Period, t.Type, t.Mode,
            t.Guests, t.Description, today);
        foreach (var message in t.Messages.Take(2))
            todayOrder.AddMessage(message.FromClient ? client.Id : todayChef.UserId, message.Text);
        Propose(todayOrder, todayChef, t.Hours, t.IngredientsCost, t.Included, today);
        todayOrder.AcceptProposal(today);
        todayOrder.ConfirmPayment(todayChef.FindAvailableDate(today)!, today);
        foreach (var message in t.Messages.Skip(2))
            todayOrder.AddMessage(message.FromClient ? client.Id : todayChef.UserId, message.Text);
        db.Orders.Add(todayOrder);
        return (history, true);
    }

    /// <summary>Order created, proposed, accepted and paid, all on <paramref name="then"/>.</summary>
    private Order PaidOrder(User client, ProfessionalProfile chef, DateOnly date, DayPeriods period, ServiceType type,
        ServiceMode mode, int guests, string description, decimal hours, decimal ingredientsCost, string included, DateOnly then)
    {
        var order = Order.Create(client, chef, OpenDay(chef, date, period), period, type, mode, guests, description, then);
        Propose(order, chef, hours, ingredientsCost, included, then);
        order.AcceptProposal(then);
        order.ConfirmPayment(chef.FindAvailableDate(date)!, then);
        return order;
    }

    /// <summary>Proposal at the chef's profile rate, with the fees of the current rule (like a real one).</summary>
    private void Propose(Order order, ProfessionalProfile chef, decimal hours, decimal ingredientsCost, string included, DateOnly then)
    {
        var price = OrderProposal.PriceFor(hours, chef.BasePrice, ingredientsCost);
        order.SendProposal(hours, chef.BasePrice, included, ingredientsCost, feeRule.Calculate(price), then);
    }

    /// <summary>Makes sure the chef offers this period on that day (adds the day or the period) and returns the date.</summary>
    private static DateOnly OpenDay(ProfessionalProfile chef, DateOnly date, DayPeriods period)
    {
        if (chef.FindAvailableDate(date) is { } day)
        {
            if (!day.Periods.HasFlag(period))
                day.SetPeriods(day.Periods | period);
        }
        else
        {
            chef.AddAvailableDate(date, period);
        }

        return date;
    }
}
