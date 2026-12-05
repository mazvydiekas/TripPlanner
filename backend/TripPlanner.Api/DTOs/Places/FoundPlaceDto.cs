namespace TripPlanner.Api.DTOs.Places;

// A named place found by text search. ResultType comes from Geoapify:
// "amenity" / "building" = a real place, "street" / "city" = no exact match found
public record FoundPlaceDto(
    string Name,
    string Address,
    double Latitude,
    double Longitude,
    string ResultType);