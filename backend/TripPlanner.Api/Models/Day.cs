namespace TripPlanner.Api.Models;

public class Day
{
    public int Id { get; set; }

    public DateOnly Date { get; set; }
    public int Order { get; set; }
    public string? WeatherSummary { get; set; }

    // Parent
    public int TripId { get; set; }
    public Trip Trip { get; set; } = null!;

    // Children
    public List<Stop> Stops { get; set; } = new();
}