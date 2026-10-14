namespace TripPlanner.Api.Models.Preferences;

public class TripPreferences
{
    public BudgetLevel Budget { get; set; } = BudgetLevel.Medium;
    public List<string> Interests { get; set; } = new();
    public TravelMode TravelMode { get; set; } = TravelMode.Walking;
}