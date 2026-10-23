namespace TripPlanner.Api.DTOs.Places;

public record PlaceDetailsDto(
    string Title,
    string Description,
    string? ImageUrl,
    string PageUrl);