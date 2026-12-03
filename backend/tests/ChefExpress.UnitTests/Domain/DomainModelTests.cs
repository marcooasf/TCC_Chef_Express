using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Domain;

public sealed class DomainModelTests
{
    private const string Hash = "hashed-password";

    [Fact]
    public void Professional_sign_up_creates_an_empty_profile()
    {
        var user = User.Create("João", "joao@example.com", Hash, UserRole.Professional);

        Assert.NotNull(user.ProfessionalProfile);
        Assert.Equal(user.Id, user.ProfessionalProfile.UserId);
    }

    [Fact]
    public void Client_sign_up_has_no_professional_profile() =>
        Assert.Null(User.Create("Maria", "maria@example.com", Hash, UserRole.Client).ProfessionalProfile);

    [Fact]
    public void User_create_rejects_unknown_role() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => User.Create("Maria", "maria@example.com", Hash, (UserRole)99));

    [Fact]
    public void User_create_trims_name_and_normalizes_email()
    {
        var user = User.Create("  Maria  ", "  Maria@Example.COM ", Hash, UserRole.Client);

        Assert.Equal("Maria", user.Name);
        Assert.Equal("maria@example.com", user.Email);
        Assert.NotEqual(Guid.Empty, user.Id);
    }

    [Theory]
    [InlineData("", "maria@example.com")]
    [InlineData("Maria", " ")]
    public void User_create_rejects_blank_fields(string name, string email) =>
        Assert.ThrowsAny<ArgumentException>(() => User.Create(name, email, Hash, UserRole.Client));

    [Fact]
    public void Adding_the_same_available_date_twice_keeps_a_single_entry()
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));
        var day = new DateOnly(2026, 12, 20);

        var first = profile.AddAvailableDate(day);
        var second = profile.AddAvailableDate(day);

        Assert.Same(first, second);
        Assert.Single(profile.AvailableDates);
        Assert.Equal(profile.Id, first.ProfessionalProfileId);
    }

    [Fact]
    public void Booking_a_period_keeps_the_rest_of_the_day_free()
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));
        var date = profile.AddAvailableDate(new DateOnly(2026, 12, 20));

        date.Book(DayPeriods.Morning);

        Assert.Equal(DayPeriods.Morning, date.BookedPeriods);
        Assert.Equal(DayPeriods.Afternoon | DayPeriods.Evening, date.FreePeriods);
        Assert.True(date.HasBookings);
        Assert.False(date.IsFullyBooked);

        date.Book(DayPeriods.Afternoon | DayPeriods.Evening);
        Assert.True(date.IsFullyBooked);
    }

    [Fact]
    public void Booking_a_period_twice_or_one_not_offered_fails()
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));
        var date = profile.AddAvailableDate(new DateOnly(2026, 12, 20), DayPeriods.Morning | DayPeriods.Evening);
        date.Book(DayPeriods.Morning);

        Assert.Throws<InvalidOperationException>(() => date.Book(DayPeriods.Morning));     // already booked
        Assert.Throws<InvalidOperationException>(() => date.Book(DayPeriods.Afternoon));   // not offered
        Assert.Throws<ArgumentException>(() => date.Book(DayPeriods.None));
        Assert.Equal(DayPeriods.Morning, date.BookedPeriods);
    }

    [Fact]
    public void New_available_date_is_free_all_day_unless_periods_are_given()
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));

        var allDay = profile.AddAvailableDate(new DateOnly(2026, 12, 20));
        var dinner = profile.AddAvailableDate(new DateOnly(2026, 12, 21), DayPeriods.Evening);

        Assert.Equal(DayPeriods.All, allDay.Periods);
        Assert.Equal(DayPeriods.Evening, dinner.Periods);
    }

    [Theory]
    [InlineData(DayPeriods.None)]
    [InlineData((DayPeriods)8)]
    public void Available_date_rejects_invalid_periods(DayPeriods periods)
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));
        var date = profile.AddAvailableDate(new DateOnly(2026, 12, 20));

        Assert.Throws<ArgumentException>(() => date.SetPeriods(periods));
        Assert.Equal(DayPeriods.All, date.Periods);
    }

    [Fact]
    public void Periods_split_into_single_periods_in_day_order()
    {
        Assert.Equal([DayPeriods.Morning, DayPeriods.Afternoon, DayPeriods.Evening], DayPeriods.All.Split());
        Assert.Equal([DayPeriods.Morning, DayPeriods.Evening], (DayPeriods.Evening | DayPeriods.Morning).Split());
        Assert.Empty(DayPeriods.None.Split());
    }

    [Theory]
    [InlineData("/images/chefs/ana.jpg")]
    [InlineData("https://cdn.example.com/a.jpg")]
    public void Photo_accepts_site_paths_and_https(string url)
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));

        profile.SetPhotoUrl(url);

        Assert.Equal(url, profile.PhotoUrl);
    }

    [Theory]
    [InlineData("http://example.com/a.jpg")]
    [InlineData("//evil.example.com/a.jpg")]
    [InlineData("javascript:alert(1)")]
    [InlineData("images/a.jpg")]
    public void Photo_rejects_other_urls(string url)
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));

        Assert.Throws<ArgumentException>(() => profile.SetPhotoUrl(url));
        Assert.Null(profile.PhotoUrl);
    }

    [Fact]
    public void Blank_photo_clears_it()
    {
        var profile = ProfessionalProfile.CreateFor(User.Create("João", "joao@example.com", Hash, UserRole.Professional));
        profile.SetPhotoUrl("/images/chefs/ana.jpg");

        profile.SetPhotoUrl("  ");

        Assert.Null(profile.PhotoUrl);
    }
}
