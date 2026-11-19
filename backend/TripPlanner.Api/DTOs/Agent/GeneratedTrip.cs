using TripPlanner.Api.DTOs.Trips;

namespace TripPlanner.Api.DTOs.Agent;

// A validated plan from the agent, ready to be saved as a trip (TripService.CreateFromPlanAsync)
public record GeneratedTrip(
    string Title,
    string City,
    double Latitude,
    double Longitude,
    string LocalCurrency,
    List<DayDto> Days);