namespace TripPlanner.Api.Models;

public class Stop
{
    public int Id { get; set; }

    public required string Name { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public StopCategory Category { get; set; } = StopCategory.Other;

    public TimeOnly StartTime { get; set; }
    public int DurationMinutes { get; set; }
    public TimeOnly EndTime => StartTime.AddMinutes(DurationMinutes);

    public string? Note { get; set; }
    // In the trip's LocalCurrency
    public decimal? EstimatedCost { get; set; }
    public string? ImageUrl { get; set; }
    public int Order { get; set; }

    // Parent
    public int DayId { get; set; }
    public Day Day { get; set; } = null!;
}