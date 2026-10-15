using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.Data.Configurations;

public class DayConfiguration : IEntityTypeConfiguration<Day>
{
    public void Configure(EntityTypeBuilder<Day> builder)
    {
        builder.Property(d => d.WeatherSummary).HasMaxLength(200);

        builder.HasOne(d => d.Trip)
               .WithMany(t => t.Days)
               .HasForeignKey(d => d.TripId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}