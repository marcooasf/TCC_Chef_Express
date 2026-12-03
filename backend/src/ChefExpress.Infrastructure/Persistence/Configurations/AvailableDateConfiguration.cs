using ChefExpress.Domain.Professionals;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChefExpress.Infrastructure.Persistence.Configurations;

internal sealed class AvailableDateConfiguration : IEntityTypeConfiguration<AvailableDate>
{
    public void Configure(EntityTypeBuilder<AvailableDate> builder)
    {
        builder.ToTable("available_dates");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Date).HasColumnType("date").IsRequired();
        // Flags (DayPeriods). Days created before periods existed count as free all day.
        builder.Property(d => d.Periods).HasDefaultValue(DayPeriods.All).HasSentinel(DayPeriods.None);
        // Flags too: the periods already paid for (always inside Periods). 0 = nothing booked.
        // Concurrency token: when two clients pay for the same period at the same time, the second UPDATE matches no
        // row (BookedPeriods changed), so the period is never sold twice (task 15).
        builder.Property(d => d.BookedPeriods).IsConcurrencyToken();
        builder.Ignore(d => d.FreePeriods);
        builder.Ignore(d => d.HasBookings);
        builder.Ignore(d => d.IsFullyBooked);

        // One row per professional per day
        builder.HasIndex(d => new { d.ProfessionalProfileId, d.Date }).IsUnique();
        // Search: "who is free on date X?"
        builder.HasIndex(d => d.Date);
    }
}
