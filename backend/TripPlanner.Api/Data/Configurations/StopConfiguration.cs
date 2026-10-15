using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.Data.Configurations;

public class StopConfiguration : IEntityTypeConfiguration<Stop>
{
    public void Configure(EntityTypeBuilder<Stop> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Note).HasMaxLength(1000);
        builder.Property(s => s.ImageUrl).HasMaxLength(1000);

        builder.Property(s => s.Category)
               .HasConversion<string>()
               .HasMaxLength(30);

        builder.Property(s => s.EstimatedCost).HasPrecision(10, 2);

        builder.HasOne(s => s.Day)
               .WithMany(d => d.Stops)
               .HasForeignKey(s => s.DayId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}