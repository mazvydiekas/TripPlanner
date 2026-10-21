using TripPlanner.Api.Models;

namespace TripPlanner.Api.DTOs.Users;

public static class UserMappings
{
    public static UserResponse ToResponse(this User user) =>
        new(user.Id, user.FirstName, user.LastName, user.Username,
            user.CreatedAt, user.UpdatedAt, user.PreferredCurrency);
}