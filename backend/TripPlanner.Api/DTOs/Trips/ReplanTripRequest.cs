using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Trips;

// What the user wants changed, e.g. "Swap the museum for a park" or "Add one more day"
public record ReplanTripRequest([Required, MinLength(3), MaxLength(2000)] string Prompt);