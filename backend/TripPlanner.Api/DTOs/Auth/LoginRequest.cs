using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Auth;

public record LoginRequest(
    [Required] string Username,
    [Required] string Password);