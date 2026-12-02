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
}
