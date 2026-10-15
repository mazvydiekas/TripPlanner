using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.Data.Configurations;

public class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.City).HasMaxLength(100).IsRequired();
        builder.Property(t => t.LocalCurrency).HasMaxLength(3).IsRequired();
        builder.Property(t => t.OriginalPrompt).HasMaxLength(2000);

        builder.OwnsOne(t => t.Preferences, p =>
        {
            p.ToJson();
            p.Property(x => x.Budget).HasConversion<string>();
            p.Property(x => x.TravelMode).HasConversion<string>();
        });

        builder.HasOne(t => t.User)
               .WithMany(u => u.Trips)
               .HasForeignKey(t => t.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}