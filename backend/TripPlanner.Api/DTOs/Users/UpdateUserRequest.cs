using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Users;

public record UpdateUserRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, MinLength(3), MaxLength(50)] string Username,
    [Required, MinLength(3), MaxLength(3)] string PreferredCurrency);