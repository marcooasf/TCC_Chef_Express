using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Domain.Common;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;
using ChefExpress.Infrastructure.Persistence.Conversions;

using Microsoft.EntityFrameworkCore;

namespace ChefExpress.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ProfessionalProfile> ProfessionalProfiles => Set<ProfessionalProfile>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<AvailableDate> AvailableDates => Set<AvailableDate>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderReview> Reviews => Set<OrderReview>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    /// <summary>
    /// Every save (also the <see cref="IUnitOfWork"/> one): a concurrency token that no longer matches becomes a
    /// <see cref="ConcurrencyConflictException"/>, so the Application layer does not depend on EF.
    /// </summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasCharSet("utf8mb4");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Ids are created in code (Entity.Id = Guid.NewGuid()). Without this, EF assumes Guid keys are generated on
        // insert, so a new child added to an aggregate already in the database (a free day, an order message) looked
        // like an existing row: EF sent an UPDATE that matched nothing and threw DbUpdateConcurrencyException.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
    }
}
