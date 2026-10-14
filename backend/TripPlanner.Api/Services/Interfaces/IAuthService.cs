using TripPlanner.Api.DTOs.Auth;
using TripPlanner.Api.DTOs.Users;

namespace TripPlanner.Api.Services.Interfaces;

public interface IAuthService
{
    Task<UserResponse> LoginAsync(LoginRequest request);
}