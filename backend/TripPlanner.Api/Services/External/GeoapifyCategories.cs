using TripPlanner.Api.Models;

namespace TripPlanner.Api.Services.External;

// Maps our StopCategory to Geoapify Places API category strings
public static class GeoapifyCategories
{
    public static string? ToGeoapify(StopCategory category) => category switch
    {
        StopCategory.Sight => "tourism.sights",
        StopCategory.Museum => "entertainment.museum",
        StopCategory.Restaurant => "catering.restaurant",
        StopCategory.Cafe => "catering.cafe",
        StopCategory.Bar => "catering.bar,catering.pub",
        StopCategory.Club => "adult.nightclub",
        StopCategory.Park => "leisure.park",
        StopCategory.Shopping => "commercial.shopping_mall,commercial.marketplace",
        StopCategory.Viewpoint => "tourism.attraction.viewpoint",
        _ => null
    };
}