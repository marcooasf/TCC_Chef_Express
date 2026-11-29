using ChefExpress.Application.Auth;
using ChefExpress.Domain.Geography;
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
        Assert.True(Profiles.Select(p => p.BasePrice).Distinct().Count() >= 5);                        // price range
    }
}
