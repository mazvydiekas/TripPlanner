using Microsoft.Extensions.AI;

namespace TripPlanner.Api.Services.Agent;

// Texts shown to the user while the agent works. Keys match the tool names in TripPlannerTools.All().
public static class AgentProgressMessages
{
    public const string Started = "Planning your trip…";
    public const string Checking = "Checking the plan…";
    public const string Fixing = "Fixing problems in the plan…";
    public const string Saving = "Saving your trip…";

    public static string ForTool(string tool, AIFunctionArguments args) => tool switch
    {
        "geocode" => $"Finding {Arg(args, "text") ?? "the city"}…",
        "search_places" => $"Searching {(Arg(args, "category")?.ToLowerInvariant() ?? "places")} nearby…",
        "find_place" => $"Checking {Arg(args, "name") ?? "a place"}…",
        "get_weather" => "Checking the weather…",
        "get_route" => "Calculating routes…",
        "get_place_details" => $"Looking up {Arg(args, "name") ?? "place details"}…",
        "convert_currency" => "Converting currency…",
        _ => "Working…"
    };

    // The model's arguments arrive as JSON values; ToString gives the plain text ("Porto", "Museum")
    private static string? Arg(AIFunctionArguments args, string name) =>
        args.TryGetValue(name, out var value) ? value?.ToString() : null;
}