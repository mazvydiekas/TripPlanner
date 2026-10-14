using Microsoft.AspNetCore.Identity;
using TripPlanner.Api.DTOs.Auth;
using TripPlanner.Api.DTOs.Users;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Models;
using TripPlanner.Api.Repositories.Interfaces;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services;

public class AuthService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher) : IAuthService
{
    public async Task<UserResponse> LoginAsync(LoginRequest request)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await userRepository.GetByUsernameAsync(username);

        if (user is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedException("Invalid username or password.");
        }

        return new UserResponse(user.Id, user.FirstName, user.LastName,
            user.Username, user.CreatedAt, user.UpdatedAt);
    }
}