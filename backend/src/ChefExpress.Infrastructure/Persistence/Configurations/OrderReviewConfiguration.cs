using ChefExpress.Domain.Orders;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChefExpress.Infrastructure.Persistence.Configurations;

internal sealed class OrderReviewConfiguration : IEntityTypeConfiguration<OrderReview>
{
    public void Configure(EntityTypeBuilder<OrderReview> builder)
    {
        builder.ToTable("order_reviews");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Comment).HasMaxLength(OrderReview.CommentMaxLength);
        builder.Property(r => r.CreatedAt).IsRequired();

        builder.HasIndex(r => r.OrderId).IsUnique();
        // The profile's average and the list of reviews.
        builder.HasIndex(r => new { r.ProfessionalProfileId, r.CreatedAt });
        builder.HasOne<Domain.Professionals.ProfessionalProfile>().WithMany()
            .HasForeignKey(r => r.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);
    }
}
