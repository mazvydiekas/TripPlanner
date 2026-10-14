using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.Models;

public class Trip
{
    public int Id { get; set; }

    public required string Title { get; set; }
    public required string City { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int DayCount => EndDate.DayNumber - StartDate.DayNumber + 1;

    public string LocalCurrency { get; set; } = "EUR";
    public TripPreferences Preferences { get; set; } = new();
    public string? OriginalPrompt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Owner
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // Children
    public List<Day> Days { get; set; } = new();
}