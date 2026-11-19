using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Trips;

// MaxLength matches Trip.OriginalPrompt, so a too-long prompt fails here, before the (costly) agent run
public record GenerateTripRequest([Required, MinLength(3), MaxLength(2000)] string Prompt);