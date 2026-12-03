using ChefExpress.Domain.Orders;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChefExpress.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);

        // Orders are history (and task 16's review depends on them): users and profiles with orders cannot be deleted.
        builder.HasOne(o => o.Client).WithMany().HasForeignKey(o => o.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Professional).WithMany().HasForeignKey(o => o.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.Date).HasColumnType("date").IsRequired();

        // Enums as text, like the user's Role. Period is always a single DayPeriods value here (Order.Create).
        builder.Property(o => o.Period).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.ServiceType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.ServiceMode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Property(o => o.Description).HasMaxLength(Order.DescriptionMaxLength).IsRequired();
        builder.Property(o => o.CloseReason).HasMaxLength(Order.CloseReasonMaxLength);

        builder.HasMany(o => o.Messages).WithOne().HasForeignKey(m => m.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(o => o.Proposals).WithOne().HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(o => o.CurrentProposal);

        // Task 16: one review per order.
        builder.HasOne(o => o.Review).WithOne().HasForeignKey<OrderReview>(r => r.OrderId).OnDelete(DeleteBehavior.Cascade);

        // Client's "my orders", newest first.
        builder.HasIndex(o => new { o.ClientId, o.CreatedAt });
        // Professional's orders, and "other orders on the same day" (task 15).
        builder.HasIndex(o => new { o.ProfessionalProfileId, o.Date });
        builder.HasIndex(o => o.Status);
    }
}
