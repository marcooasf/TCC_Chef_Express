using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Domain;

public sealed class ProfessionalProfileTests
{
    private static readonly Skill Barbecue = new(2, "Churrasco");
    private static readonly Skill Pastry = new(3, "Confeitaria");
    private static readonly Skill Vegan = new(5, "Comida Vegetariana/Vegana");

    private static ProfessionalProfile NewProfile() =>
        User.Create("Ana", "ana@example.com", "hash", UserRole.Professional).ProfessionalProfile!;

    [Fact]
    public void Update_details_trims_description_and_sets_price()
    {
        var profile = NewProfile();

        profile.UpdateDetails("  Churrasco para festas  ", 120m);

        Assert.Equal("Churrasco para festas", profile.Description);
        Assert.Equal(120m, profile.BasePrice);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_details_rejects_blank_description(string description) =>
        Assert.Throws<ArgumentException>(() => NewProfile().UpdateDetails(description, 80m));

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10_000.01)]
    public void Update_details_rejects_price_out_of_range(decimal price) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NewProfile().UpdateDetails("Churrasco", price));

    [Fact]
    public void Update_details_rejects_too_long_description() =>
        Assert.Throws<ArgumentException>(() =>
            NewProfile().UpdateDetails(new string('a', ProfessionalProfile.DescriptionMaxLength + 1), 100m));

    [Fact]
    public void Set_skills_replaces_the_list_without_duplicates()
    {
        var profile = NewProfile();
        profile.SetSkills([Barbecue, Pastry]);

        profile.SetSkills([Pastry, Vegan, Vegan]);

        Assert.Equal([3, 5], profile.Skills.Select(s => s.Id).Order());
    }

    [Fact]
    public void Set_skills_requires_at_least_one() =>
        Assert.Throws<ArgumentException>(() => NewProfile().SetSkills([]));

    [Fact]
    public void Profile_is_complete_only_with_address_price_and_skill()
    {
        var profile = NewProfile();
        Assert.False(profile.IsComplete);

        profile.UpdateAddress("Recife", "PE", null);
        profile.UpdateDetails("Churrasco", 100m);
        Assert.False(profile.IsComplete);

        profile.SetSkills([Barbecue]);
        Assert.True(profile.IsComplete);
    }

    private static readonly DateOnly Day = new(2026, 12, 20);

    [Fact]
    public void Set_available_date_adds_a_new_day()
    {
        var profile = NewProfile();

        var day = profile.SetAvailableDate(Day, DayPeriods.Morning | DayPeriods.Evening);

        Assert.Equal(DayPeriods.Morning | DayPeriods.Evening, day.Periods);
        Assert.Single(profile.AvailableDates);
    }

    [Fact]
    public void Set_available_date_changes_the_periods_of_an_existing_day()
    {
        var profile = NewProfile();
        profile.SetAvailableDate(Day, DayPeriods.All);

        profile.SetAvailableDate(Day, DayPeriods.Afternoon);

        Assert.Equal(DayPeriods.Afternoon, Assert.Single(profile.AvailableDates).Periods);
    }

    [Fact]
    public void Set_available_date_rejects_no_period() =>
        Assert.Throws<ArgumentException>(() => NewProfile().SetAvailableDate(Day, DayPeriods.None));

    [Fact]
    public void Free_periods_of_a_day_with_a_booking_can_change_but_the_booked_one_stays()
    {
        var profile = NewProfile();
        profile.SetAvailableDate(Day, DayPeriods.All).Book(DayPeriods.Morning);

        profile.SetAvailableDate(Day, DayPeriods.Morning | DayPeriods.Evening);   // takes out the free afternoon

        var day = profile.FindAvailableDate(Day)!;
        Assert.Equal((DayPeriods.Morning | DayPeriods.Evening, DayPeriods.Evening), (day.Periods, day.FreePeriods));
        Assert.Throws<InvalidOperationException>(() => profile.SetAvailableDate(Day, DayPeriods.Evening)); // takes out the booked morning
        Assert.Equal(DayPeriods.Morning | DayPeriods.Evening, day.Periods);
    }

    [Fact]
    public void Remove_available_date_takes_the_day_out()
    {
        var profile = NewProfile();
        profile.SetAvailableDate(Day, DayPeriods.All);

        Assert.True(profile.RemoveAvailableDate(Day));
        Assert.Empty(profile.AvailableDates);
    }

    [Fact]
    public void Removing_a_day_that_is_not_in_the_agenda_returns_false() =>
        Assert.False(NewProfile().RemoveAvailableDate(Day));

    [Fact]
    public void Day_with_a_booked_period_cannot_be_removed()
    {
        var profile = NewProfile();
        profile.SetAvailableDate(Day, DayPeriods.All).Book(DayPeriods.Evening);

        Assert.Throws<InvalidOperationException>(() => profile.RemoveAvailableDate(Day));
        Assert.Single(profile.AvailableDates);
    }
}
