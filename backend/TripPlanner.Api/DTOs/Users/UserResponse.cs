namespace TripPlanner.Api.DTOs.Users;

public record UserResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Username,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string PreferredCurrency);