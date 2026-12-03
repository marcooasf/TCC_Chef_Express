using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChefExpress.Infrastructure.Persistence.Configurations;

internal sealed class OrderMessageConfiguration : IEntityTypeConfiguration<OrderMessage>
{
    public void Configure(EntityTypeBuilder<OrderMessage> builder)
    {
        builder.ToTable("order_messages");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Text).HasMaxLength(OrderMessage.TextMaxLength).IsRequired();
        builder.Property(m => m.SentAt).IsRequired();

        builder.HasOne<User>().WithMany().HasForeignKey(m => m.AuthorId).OnDelete(DeleteBehavior.Restrict);

        // The conversation loads in order.
        builder.HasIndex(m => new { m.OrderId, m.SentAt });
    }
}
