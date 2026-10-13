using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Users;

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8), MaxLength(100)] string NewPassword);