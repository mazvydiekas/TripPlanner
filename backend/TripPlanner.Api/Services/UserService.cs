using Microsoft.AspNetCore.Identity;
using TripPlanner.Api.DTOs.Users;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Models;
using TripPlanner.Api.Repositories.Interfaces;
using TripPlanner.Api.Services.Interfaces;
using TripPlanner.Api.Validators;

namespace TripPlanner.Api.Services;

public class UserService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher) : IUserService
{
    public async Task<IEnumerable<UserResponse>> GetAllAsync()
    {
        var users = await userRepository.GetAllAsync();
        return users.Select(u => u.ToResponse());
    }

    public async Task<UserResponse> GetByIdAsync(Guid id)
    {
        var user = await GetUserOrThrowAsync(id);
        return user.ToResponse();
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request)
    {
        var username = UserValidator.NormalizeAndValidateUsername(request.Username);

        if (await userRepository.UsernameExistsAsync(username))
            throw new ConflictException($"Username '{username}' is already taken.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Username = username,
            CreatedAt = DateTime.UtcNow
        };
        if (request.PreferredCurrency is not null)
            user.PreferredCurrency = UserValidator.NormalizeAndValidateCurrency(request.PreferredCurrency);

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await userRepository.AddAsync(user);
        return user.ToResponse();
    }

    public async Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request)
    {
        var user = await GetUserOrThrowAsync(id);
        var username = UserValidator.NormalizeAndValidateUsername(request.Username);

        if (username != user.Username && await userRepository.UsernameExistsAsync(username))
            throw new ConflictException($"Username '{username}' is already taken.");

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Username = username;
        user.UpdatedAt = DateTime.UtcNow;
        user.PreferredCurrency = UserValidator.NormalizeAndValidateCurrency(request.PreferredCurrency);

        await userRepository.UpdateAsync(user);
        return user.ToResponse();
    }

    public async Task ChangePasswordAsync(Guid id, ChangePasswordRequest request)
    {
        var user = await GetUserOrThrowAsync(id);

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
            throw new BadRequestException("Current password is incorrect.");

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await userRepository.UpdateAsync(user);
    }

    public async Task DeleteAsync(Guid id)
    {
        var user = await GetUserOrThrowAsync(id);
        await userRepository.DeleteAsync(user);
    }

    // --- helpers ---

    private async Task<User> GetUserOrThrowAsync(Guid id) =>
        await userRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"User with id '{id}' was not found.");
}