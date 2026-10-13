using TripPlanner.Api.Exceptions;

namespace TripPlanner.Api.Validators;

public static class UserValidator
{
    private const int UsernameMinLength = 3;
    private const int UsernameMaxLength = 50;

    public static string NormalizeAndValidateUsername(string username)
    {
        var normalized = username.Trim().ToLowerInvariant();

        if (normalized.Length < UsernameMinLength)
            throw new BadRequestException($"Username must be at least {UsernameMinLength} characters.");

        if (normalized.Length > UsernameMaxLength)
            throw new BadRequestException($"Username must be at most {UsernameMaxLength} characters.");

        if (!normalized.All(c => char.IsLetterOrDigit(c) || c is '_' or '.'))
            throw new BadRequestException("Username can only contain letters, digits, '_' and '.'.");

        return normalized;
    }
}
