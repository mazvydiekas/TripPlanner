using System.ComponentModel.DataAnnotations;
using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.DTOs.Trips;

public record CreateTripRequest(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(100)] string City,
    [Required, Range(-90, 90)] double? Latitude,
    [Required, Range(-180, 180)] double? Longitude,
    [Required] DateOnly? StartDate,
    [Required] DateOnly? EndDate,
    [StringLength(3, MinimumLength = 3)] string? LocalCurrency,
    TripPreferences? Preferences) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate > EndDate)
            yield return new ValidationResult(
                "StartDate must be on or before EndDate.",
                [nameof(StartDate), nameof(EndDate)]);
    }
}
