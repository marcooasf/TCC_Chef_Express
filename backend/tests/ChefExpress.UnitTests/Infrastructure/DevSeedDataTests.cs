using ChefExpress.Application.Auth;
using ChefExpress.Domain.Geography;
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
        Assert.Contains(Profiles, p => p.Dates.Length > 0 && p.Dates.All(d => d.Booked));              // fully booked
        Assert.Contains(Profiles, p => p.Dates.Any(d => d.Booked) && p.Dates.Any(d => !d.Booked));     // partly booked
        Assert.Contains(Profiles, p => p.State != "SC");                                               // other state
        Assert.True(Profiles.Count(p => p.Dates.Any(d => d.DaysFromToday == DevSeedData.SharedDay && !d.Booked)) >= 5);
        Assert.True(Profiles.Select(p => p.BasePrice).Distinct().Count() >= 5);
        Assert.Equal(Profiles.Count(), Profiles.Select(p => p.PhotoUrl).Distinct().Count()); // one photo each                        // price range
        // Period filter on the shared day: some free only at night, some never at night.
        var sharedDays = Profiles.SelectMany(p => p.Dates).Where(d => d.DaysFromToday == DevSeedData.SharedDay && !d.Booked).ToList();
        Assert.Contains(sharedDays, d => d.Periods == DayPeriods.Evening);
        Assert.Contains(sharedDays, d => !d.Periods.HasFlag(DayPeriods.Evening));
    }
}

public sealed class SeedAgendaTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly SeedDate[] Seed = [new(-3), new(2), new(7, Booked: true), new(10)];

    private static DateOnly Day(int offset) => Today.AddDays(offset);

    [Fact]
    public void New_profile_gets_every_seed_day()
    {
        var plan = SeedAgenda.Plan([], Seed, Today);

        Assert.Equal(
            [new AgendaDay(Day(-3), false), new AgendaDay(Day(2), false), new AgendaDay(Day(7), true), new AgendaDay(Day(10), false)],
            plan.ToAdd);
        Assert.Empty(plan.ToBook);
        Assert.Empty(plan.ToRemove);
    }

    [Fact]
    public void Agenda_already_up_to_date_is_left_alone()
    {
        var current = new[] { new AgendaDay(Day(-3), false), new AgendaDay(Day(2), false), new AgendaDay(Day(7), true), new AgendaDay(Day(10), false) };

        Assert.True(SeedAgenda.Plan(current, Seed, Today).IsEmpty);
    }

    [Fact]
    public void Agenda_seeded_days_ago_moves_to_today()
    {
        // Seeded 4 days earlier: every day is 4 days behind.
        var current = new[] { new AgendaDay(Day(-7), false), new AgendaDay(Day(-2), false), new AgendaDay(Day(3), true), new AgendaDay(Day(6), false) };

        var plan = SeedAgenda.Plan(current, Seed, Today);

        Assert.Equal([Day(-3), Day(2), Day(7), Day(10)], plan.ToAdd.Select(d => d.Date));
        Assert.True(plan.ToAdd.Single(d => d.Date == Day(7)).Booked);
        Assert.Equal([Day(6)], plan.ToRemove);   // free future day not in the seed
        Assert.Empty(plan.ToBook);               // past days and the old booked day (+3) stay
    }

    [Fact]
    public void Bookings_made_while_testing_are_kept_and_never_unbooked()
    {
        var current = new[] { new AgendaDay(Day(2), true), new AgendaDay(Day(5), true), new AgendaDay(Day(7), false), new AgendaDay(Day(10), false) };

        var plan = SeedAgenda.Plan(current, Seed, Today);

        Assert.DoesNotContain(Day(5), plan.ToRemove);   // booked during a test: kept
        Assert.Equal([Day(7)], plan.ToBook);            // the seed wants this day booked
        Assert.Equal([Day(-3)], plan.ToAdd.Select(d => d.Date));
        Assert.Empty(plan.ToRemove);
    }

    [Fact]
    public void Seed_periods_are_applied_to_new_and_existing_days()
    {
        SeedDate[] seed = [new(2, Periods: DayPeriods.Morning), new(10, Periods: DayPeriods.Evening)];
        var current = new[] { new AgendaDay(Day(10), false) };   // created before periods existed: all day

        var plan = SeedAgenda.Plan(current, seed, Today);

        Assert.Equal([new AgendaDay(Day(2), false, DayPeriods.Morning)], plan.ToAdd);
        Assert.Equal([new PeriodChange(Day(10), DayPeriods.Evening)], plan.ToSetPeriods);
        Assert.True(SeedAgenda.Plan([new AgendaDay(Day(2), false, DayPeriods.Morning), new AgendaDay(Day(10), false, DayPeriods.Evening)], seed, Today).IsEmpty);
    }
}
