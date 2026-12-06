using System.Globalization;
using System.Net;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.External;

public class PlaceDetailsService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<PlaceDetailsService> logger) : IPlaceDetailsService
{
    // An article farther than this from the place is a different place with the same name
    private const double MaxDistanceKm = 2;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(7);

    // Stop names come from OpenStreetMap ("Livraria Lello e Irmão") and rarely match a Wikipedia
    // title exactly, so search for an article with this name within 1 km of the place instead.
    // A restaurant without an article gets no hits instead of a random one.
    private async Task<string?> FindArticleTitleAsync(string name, double lat, double lon, CancellationToken ct)
    {
        // "Ponte Luiz I (tabuleiro superior)" → "Ponte Luiz I": the part in brackets is rarely in the article
        var cut = name.IndexOf('(');
        var text = (cut > 0 ? name[..cut] : name).Trim();

        // Invariant culture keeps "." in the coordinates; nearcoord limits the search to 1 km around the place
        var search = string.Create(CultureInfo.InvariantCulture, $"{text} nearcoord:1km,{lat:F4},{lon:F4}");
        var url = $"w/api.php?action=query&list=search&srlimit=1&format=json&srsearch={Uri.EscapeDataString(search)}";

        var response = await http.GetFromJsonAsync<WikiSearchResponse>(url, ct);
        return response?.Query?.Search?.FirstOrDefault()?.Title;
    }

    public async Task<PlaceDetailsDto?> GetDetailsAsync(
        string name, double lat, double lon, CancellationToken ct = default)
    {
        var key = string.Create(CultureInfo.InvariantCulture,
            $"placedetails:{name.ToLowerInvariant()}:{lat:F3}:{lon:F3}");

        // "No article" (null) is cached too, so unknown places don't hit Wikipedia again
        return await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Place details cache miss for {Name}, calling Wikipedia", name);

            var articleTitle = await FindArticleTitleAsync(name, lat, lon, ct);
            if (articleTitle is null)
                return null;

            // Wikipedia titles use underscores; escaping handles names like "Café Majestic"
            var title = Uri.EscapeDataString(articleTitle.Replace(' ', '_'));

            WikiSummary? summary;
            try
            {
                summary = await http.GetFromJsonAsync<WikiSummary>($"api/rest_v1/page/summary/{title}", ct);
            }
            // 404 = no article with this title, which is a normal answer for small places
            catch (ExternalServiceException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            // "disambiguation" pages only list other articles with the same name
            if (summary is null || summary.Type != "standard" || string.IsNullOrWhiteSpace(summary.Extract))
                return null;

            if (summary.Coordinates is { } c && DistanceKm(lat, lon, c.Lat, c.Lon) > MaxDistanceKm)
                return null;

            return new PlaceDetailsDto(
                Title: summary.Title ?? name,
                Description: summary.Extract,
                ImageUrl: summary.Thumbnail?.Source,
                PageUrl: summary.ContentUrls?.Desktop.Page ?? string.Empty);
        });
    }

    // Flat-earth approximation – accurate enough at city scale
    private static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var x = (lon2 - lon1) * Math.Cos((lat1 + lat2) / 2 * Math.PI / 180);
        var y = lat2 - lat1;
        return Math.Sqrt(x * x + y * y) * 111.32; // km per degree
    }

    // Shape of Wikipedia's page summary – used only inside this service
    private record WikiSummary(
        string? Type,
        string? Title,
        string? Extract,
        WikiImage? Thumbnail,
        WikiCoordinates? Coordinates,
        [property: JsonPropertyName("content_urls")] WikiContentUrls? ContentUrls);

    private record WikiImage(string Source);

    private record WikiCoordinates(double Lat, double Lon);

    private record WikiContentUrls(WikiPageUrl Desktop);

    private record WikiPageUrl(string Page);

    private record WikiSearchResponse(WikiSearchQuery? Query);

    private record WikiSearchQuery(List<WikiSearchHit>? Search);

    private record WikiSearchHit(string Title);
}