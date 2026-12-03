using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;
using ChefExpress.Infrastructure.Persistence;
using ChefExpress.Infrastructure.Persistence.Conversions;

using Microsoft.EntityFrameworkCore;

namespace ChefExpress.UnitTests.Infrastructure;

/// <summary>Model conventions of <see cref="AppDbContext"/>, checked without a database (nothing connects).</summary>
public sealed class PersistenceConventionsTests
{
    private static AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseMySql("Server=localhost;Database=unused", new MariaDbServerVersion(new Version(11, 8, 0)))
        .Options);

    [Fact]
    public void Child_added_to_a_saved_aggregate_is_inserted_not_updated()
    {
        using var db = CreateContext();
        var user = User.Create("Ana", "ana@example.com", "hash", UserRole.Professional);
        db.Attach(user); // as if loaded from the database
        var profile = user.ProfessionalProfile!;

        var day = profile.AddAvailableDate(new DateOnly(2026, 12, 10));
        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(day).State);      // INSERT, not an UPDATE of a missing row
        Assert.Equal(EntityState.Modified, db.Entry(profile).State); // only UpdatedAt changed
        Assert.Equal(EntityState.Unchanged, db.Entry(user).State);
    }

    [Fact]
    public void Datetimes_are_read_back_as_utc()
    {
        using var db = CreateContext();
        var createdAt = db.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.CreatedAt))!;
        Assert.IsType<UtcDateTimeConverter>(createdAt.GetValueConverter());

        var converter = new UtcDateTimeConverter();
        var fromDatabase = (DateTime)converter.ConvertFromProvider(new DateTime(2026, 11, 29, 22, 3, 0, DateTimeKind.Unspecified))!;
        Assert.Equal(DateTimeKind.Utc, fromDatabase.Kind);
        Assert.Equal(new DateTime(2026, 11, 29, 22, 3, 0), fromDatabase);

        var local = new DateTime(2026, 11, 29, 19, 3, 0, DateTimeKind.Local);
        Assert.Equal(local.ToUniversalTime(), (DateTime)converter.ConvertToProvider(local)!);
    }

    private static Order NewOrder()
    {
        var today = new DateOnly(2026, 12, 3);
        var client = User.Create("Carla", "carla@example.com", "hash", UserRole.Client);
        var chef = User.Create("Ana", "ana@example.com", "hash", UserRole.Professional).ProfessionalProfile!;
        chef.SetAvailableDate(today.AddDays(7), DayPeriods.All);
        return Order.Create(client, chef, today.AddDays(7), DayPeriods.Evening, ServiceType.Event,
            ServiceMode.CookOnly, 12, "Jantar", today);
    }

    [Fact]
    public void Message_and_proposal_added_to_a_saved_order_are_inserted()
    {
        using var db = CreateContext();
        var order = NewOrder();
        db.Attach(order); // as if loaded from the database

        var message = order.AddMessage(order.ClientId, "Olá!");
        var proposal = order.SendProposal(4m, 37.5m, "Ingredientes", 0m, new ProposalFees(10m, 7.5m, 0.05m, 10m, 0.05m, 5m),
            new DateOnly(2026, 12, 3));
        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(message).State);
        Assert.Equal(EntityState.Added, db.Entry(proposal).State);
        Assert.Equal(EntityState.Modified, db.Entry(order).State); // status and UpdatedAt
    }

    [Fact]
    public void Order_enums_are_stored_as_text_and_money_with_two_decimals()
    {
        using var db = CreateContext();
        var order = db.Model.FindEntityType(typeof(Order))!;
        var proposal = db.Model.FindEntityType(typeof(OrderProposal))!;

        foreach (var name in new[] { nameof(Order.Status), nameof(Order.Period), nameof(Order.ServiceType), nameof(Order.ServiceMode) })
            Assert.Equal(typeof(string), order.FindProperty(name)!.GetProviderClrType());
        Assert.Equal(typeof(string), proposal.FindProperty(nameof(OrderProposal.Status))!.GetProviderClrType());

        Assert.Equal((10, 2), Precision(proposal, nameof(OrderProposal.ServicePrice)));
        Assert.Equal((10, 2), Precision(proposal, nameof(OrderProposal.ClientFee)));
        Assert.Equal((4, 1), Precision(proposal, nameof(OrderProposal.Hours)));
        Assert.Equal((5, 4), Precision(proposal, nameof(OrderProposal.ClientFeePercent)));

        Assert.Null(order.FindNavigation(nameof(Order.CurrentProposal)));
        Assert.Null(proposal.FindProperty(nameof(OrderProposal.ClientTotal)));
        Assert.Null(proposal.FindProperty(nameof(OrderProposal.ProfessionalNet)));
    }

    private static (int?, int?) Precision(Microsoft.EntityFrameworkCore.Metadata.IEntityType type, string property)
    {
        var p = type.FindProperty(property)!;
        return (p.GetPrecision(), p.GetScale());
    }
}
