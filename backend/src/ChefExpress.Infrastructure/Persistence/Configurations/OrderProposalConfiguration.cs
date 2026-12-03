using ChefExpress.Domain.Orders;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChefExpress.Infrastructure.Persistence.Configurations;

internal sealed class OrderProposalConfiguration : IEntityTypeConfiguration<OrderProposal>
{
    public void Configure(EntityTypeBuilder<OrderProposal> builder)
    {
        builder.ToTable("order_proposals");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Hours).HasPrecision(4, 1);
        builder.Property(p => p.Ingredients).HasMaxLength(OrderProposal.IngredientsMaxLength).IsRequired();

        // Money: decimal(10,2), like the profile's BasePrice.
        builder.Property(p => p.ServicePrice).HasPrecision(10, 2);
        builder.Property(p => p.HourlyRate).HasPrecision(10, 2);
        builder.Property(p => p.IngredientsCost).HasPrecision(10, 2);
        builder.Property(p => p.ClientFee).HasPrecision(10, 2);
        builder.Property(p => p.ProfessionalFee).HasPrecision(10, 2);
        builder.Property(p => p.ClientFeeMinimum).HasPrecision(10, 2);
        builder.Property(p => p.ProfessionalFeeMinimum).HasPrecision(10, 2);

        // Percentages as fractions (0.05 = 5%), with room for something like 2.75% (0.0275).
        builder.Property(p => p.ClientFeePercent).HasPrecision(5, 4);
        builder.Property(p => p.ProfessionalFeePercent).HasPrecision(5, 4);

        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.SentAt).IsRequired();

        builder.Ignore(p => p.ClientTotal);
        builder.Ignore(p => p.ProfessionalNet);

        builder.HasIndex(p => new { p.OrderId, p.SentAt });
    }
}
