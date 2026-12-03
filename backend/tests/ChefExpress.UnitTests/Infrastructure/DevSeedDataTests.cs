using ChefExpress.Application.Auth;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;
using ChefExpress.Infrastructure.Persistence.Seeding;

namespace ChefExpress.UnitTests.Infrastructure;

public sealed class DevSeedDataTests
{
    private static readonly IReadOnlyList<SeedAccount> Accounts = DevSeedData.Accounts;
    private static IEnumerable<SeedProfile> Profiles => Accounts.Select(a => a.Profile).OfType<SeedProfile>();

    [Fact]
    public void Accounts_are_unique_dev_only_and_pass_sign_up_validation()
    {
        Assert.Equal(Accounts.Count, Accounts.Select(a => a.Email).Distinct().Count());
        Assert.All(Accounts, a => Assert.EndsWith(DevSeedData.EmailDomain, a.Email));
        Assert.All(Accounts, a => Assert.Empty(AuthValidator.Validate(
            new RegisterRequest(a.Name, a.Email, DevSeedData.Password, a.Role))));
    }

    [Fact]
    public void Profiles_are_valid_for_the_domain()
    {
        Assert.All(Accounts.Where(a => a.Profile is not null), a => Assert.Equal(UserRole.Professional, a.Role));
        Assert.All(Profiles, p =>
        {
            Assert.True(BrazilianStates.IsValid(p.State));
            Assert.All(p.SkillIds, id => Assert.InRange(id, 1, 5));
            Assert.Equal(p.Dates.Length, p.Dates.Select(d => d.DaysFromToday).Distinct().Count());
            Assert.All(p.Dates, d => Assert.True(d.Periods.IsValid()));
            Assert.NotNull(p.PhotoUrl);
            if (p.Latitude is { } lat && p.Longitude is { } lon)
                _ = new GeoPoint(lat, lon); // throws if out of range
        });
    }

    [Fact]
    public void Covers_the_scenarios_the_search_and_orders_need()
    {
        Assert.True(Accounts.Count(a => a.Role == UserRole.Client) >= 2);
        Assert.Contains(Accounts, a => a.Role == UserRole.Professional && a.Profile is null);           // empty profile
        Assert.Contains(Profiles, p => p.Latitude is null);                                            // no coordinates
        Assert.Contains(Profiles, p => p.Dates.All(d => d.DaysFromToday < 0));                         // no future dates
        Assert.Contains(Profiles, p => p.Dates.Length > 0 && p.Dates.All(d => d.Booked == d.Periods)); // fully booked
        Assert.Contains(Profiles, p => p.Dates.Any(d => d.Booked != DayPeriods.None)
            && p.Dates.Any(d => d.Booked == DayPeriods.None));                                         // some days booked
        Assert.Contains(Profiles.SelectMany(p => p.Dates),
            d => d.Booked != DayPeriods.None && d.Booked != d.Periods);                                 // one period booked, the rest free
        Assert.All(Profiles.SelectMany(p => p.Dates), d => Assert.Equal(d.Booked, d.Booked & d.Periods)); // booked inside offered
        Assert.Contains(Profiles, p => p.State != "SC");                                               // other state
        Assert.True(Profiles.Count(p => p.Dates.Any(d => d.DaysFromToday == DevSeedData.SharedDay && d.Booked == DayPeriods.None)) >= 5);
        Assert.True(Profiles.Select(p => p.BasePrice).Distinct().Count() >= 5);
        Assert.Equal(Profiles.Count(), Profiles.Select(p => p.PhotoUrl).Distinct().Count()); // one photo each                        // price range
        // Period filter on the shared day: some free only at night, some never at night.
        var sharedDays = Profiles.SelectMany(p => p.Dates).Where(d => d.DaysFromToday == DevSeedData.SharedDay && d.Booked == DayPeriods.None).ToList();
        Assert.Contains(sharedDays, d => d.Periods == DayPeriods.Evening);
        Assert.Contains(sharedDays, d => !d.Periods.HasFlag(DayPeriods.Evening));
    }
}

public sealed class SeedAgendaTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly SeedDate[] Seed = [new(-3), new(2), new(7, Booked: DayPeriods.All), new(10)];
    private const DayPeriods Morning = DayPeriods.Morning, Evening = DayPeriods.Evening, All = DayPeriods.All;

    private static DateOnly Day(int offset) => Today.AddDays(offset);

    [Fact]
    public void New_profile_gets_every_seed_day()
    {
        var plan = SeedAgenda.Plan([], Seed, Today);

        Assert.Equal(
            [new AgendaDay(Day(-3)), new AgendaDay(Day(2)), new AgendaDay(Day(7), All), new AgendaDay(Day(10))],
            plan.ToAdd);
        Assert.Empty(plan.ToBook);
        Assert.Empty(plan.ToRemove);
    }

    [Fact]
    public void Agenda_already_up_to_date_is_left_alone()
    {
        var current = new[] { new AgendaDay(Day(-3)), new AgendaDay(Day(2)), new AgendaDay(Day(7), All), new AgendaDay(Day(10)) };

        Assert.True(SeedAgenda.Plan(current, Seed, Today).IsEmpty);
    }

    [Fact]
    public void Agenda_seeded_days_ago_moves_to_today()
    {
        // Seeded 4 days earlier: every day is 4 days behind.
        var current = new[] { new AgendaDay(Day(-7)), new AgendaDay(Day(-2)), new AgendaDay(Day(3), All), new AgendaDay(Day(6)) };

        var plan = SeedAgenda.Plan(current, Seed, Today);

        Assert.Equal([Day(-3), Day(2), Day(7), Day(10)], plan.ToAdd.Select(d => d.Date));
        Assert.Equal(All, plan.ToAdd.Single(d => d.Date == Day(7)).Booked);
        Assert.Equal([Day(6)], plan.ToRemove);   // free future day not in the seed
        Assert.Empty(plan.ToBook);               // past days and the old booked day (+3) stay
    }

    [Fact]
    public void Bookings_made_while_testing_are_kept_and_never_unbooked()
    {
        var current = new[] { new AgendaDay(Day(2), All), new AgendaDay(Day(5), Morning), new AgendaDay(Day(7)), new AgendaDay(Day(10)) };

        var plan = SeedAgenda.Plan(current, Seed, Today);

        Assert.DoesNotContain(Day(5), plan.ToRemove);                 // a period booked during a test: kept
        Assert.Equal([new PeriodChange(Day(7), All)], plan.ToBook);    // the seed wants this day booked
        Assert.Equal([Day(-3)], plan.ToAdd.Select(d => d.Date));
        Assert.Empty(plan.ToRemove);
        Assert.Empty(plan.ToSetPeriods);                              // day 2 keeps its booking
    }

    [Fact]
    public void Seed_periods_are_applied_to_new_and_existing_days()
    {
        SeedDate[] seed = [new(2, Periods: Morning), new(10, Periods: Evening)];
        var current = new[] { new AgendaDay(Day(10)) };   // created before periods existed: all day

        var plan = SeedAgenda.Plan(current, seed, Today);

        Assert.Equal([new AgendaDay(Day(2), Periods: Morning)], plan.ToAdd);
        Assert.Equal([new PeriodChange(Day(10), Evening)], plan.ToSetPeriods);
        Assert.True(SeedAgenda.Plan([new AgendaDay(Day(2), Periods: Morning), new AgendaDay(Day(10), Periods: Evening)], seed, Today).IsEmpty);
    }

    [Fact]
    public void Only_the_missing_periods_are_booked()
    {
        SeedDate[] seed = [new(10, Booked: Morning | Evening)];
        var current = new[] { new AgendaDay(Day(10), Morning) };   // the morning is already booked

        var plan = SeedAgenda.Plan(current, seed, Today);

        Assert.Equal([new PeriodChange(Day(10), Evening)], plan.ToBook);
    }

    [Fact]
    public void A_period_booked_while_testing_is_never_taken_out_of_the_offered_periods()
    {
        SeedDate[] seed = [new(10, Periods: Evening)];
        var current = new[] { new AgendaDay(Day(10), Morning) };   // all day, morning booked during a test

        var plan = SeedAgenda.Plan(current, seed, Today);

        Assert.Equal([new PeriodChange(Day(10), Morning | Evening)], plan.ToSetPeriods);   // the afternoon goes, the morning stays
        Assert.Empty(plan.ToBook);
    }
}

public sealed class DevSeedOrdersTests
{
    private static readonly Dictionary<string, SeedAccount> Accounts = DevSeedData.Accounts.ToDictionary(a => a.Email);

    [Fact]
    public void Demo_orders_use_seed_accounts_on_the_right_side()
    {
        foreach (var (client, chef) in DevSeedOrders.History.Select(o => (o.ClientEmail, o.ChefEmail))
            .Append((DevSeedOrders.Today.ClientEmail, DevSeedOrders.Today.ChefEmail)))
        {
            Assert.Equal(UserRole.Client, Accounts[client].Role);
            Assert.NotNull(Accounts[chef].Profile);   // a complete professional profile
        }
    }

    [Fact]
    public void Demo_orders_follow_the_proposal_and_review_rules()
    {
        Assert.All(DevSeedOrders.History, o =>
        {
            Assert.True(o.DaysAgo > 0);
            Assert.InRange(o.Rating, OrderReview.MinRating, OrderReview.MaxRating);
            Assert.True(o.Comment is null || o.Comment.Length <= OrderReview.CommentMaxLength);
            Assert.True(o.Mode == ServiceMode.FullService || o.IngredientsCost == 0, "Só cozinha has no ingredients cost");
            Assert.InRange(o.Hours, OrderProposal.MinHours, OrderProposal.MaxHours);
        });
        var today = DevSeedOrders.Today;
        Assert.True(today.Mode == ServiceMode.FullService || today.IngredientsCost == 0);

        // One order per chef, day and period (each one books it).
        Assert.Equal(DevSeedOrders.History.Count,
            DevSeedOrders.History.Select(o => (o.ChefEmail, o.DaysAgo, o.Period)).Distinct().Count());
    }

    [Fact]
    public void Some_professionals_stay_without_reviews_so_both_states_show()
    {
        var reviewed = DevSeedOrders.History.Select(o => o.ChefEmail).ToHashSet();
        var listed = DevSeedData.Accounts.Where(a => a.Profile is { } p && p.Dates.Any(d => d.DaysFromToday > 0));

        Assert.Contains(listed, a => !reviewed.Contains(a.Email));
        Assert.True(reviewed.Count >= 4);
    }
}
