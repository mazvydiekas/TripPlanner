using System.Globalization;
using TripPlanner.Api.DTOs.Agent;
using TripPlanner.Api.DTOs.Trips;

namespace TripPlanner.Api.Services.Agent;

// Checks the agent's plan and converts it to trip DTOs.
// Validate collects every problem (not just the first) so the list can be sent back to the LLM to fix.
public static class AgentPlanConverter
{
    private const string TimeFormat = "HH:mm";

    public static List<string> Validate(AgentPlan plan)
    {
        var errors = new List<string>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (string.IsNullOrWhiteSpace(plan.Message))
            errors.Add("\"message\" is empty.");

        // Trip-level fields are only needed when there is a plan to save
        if (plan.Days.Count > 0)
        {
            if (string.IsNullOrWhiteSpace(plan.Title) || plan.Title.Length > 200)
                errors.Add("\"title\" must be 1–200 characters.");
            if (string.IsNullOrWhiteSpace(plan.City) || plan.City.Length > 100)
                errors.Add("\"city\" must be 1–100 characters.");
            if (plan.Latitude is null or < -90 or > 90 || plan.Longitude is null or < -180 or > 180)
                errors.Add("\"latitude\" / \"longitude\" of the city are missing or invalid.");
            if (plan.LocalCurrency is not null && (plan.LocalCurrency.Length != 3 || !plan.LocalCurrency.All(char.IsAsciiLetter)))
                errors.Add($"\"localCurrency\" \"{plan.LocalCurrency}\" is not a 3-letter currency code.");
            if (plan.Days.Count > TripService.MaxTripDays)
                errors.Add($"A trip can be at most {TripService.MaxTripDays} days long.");
        }

        DateOnly? previousDate = null;
        for (var d = 0; d < plan.Days.Count; d++)
        {
            var day = plan.Days[d];
            var dayPath = $"days[{d}]";

            if (day.Date < today)
                errors.Add($"{dayPath}.date {day.Date:yyyy-MM-dd} is in the past.");
            // A trip is a continuous date range (StartDate..EndDate), so days can't skip dates
            if (previousDate is not null && day.Date != previousDate.Value.AddDays(1))
                errors.Add($"{dayPath}.date must be the day after the previous day (days must be consecutive).");
            if (day.WeatherSummary?.Length > 200)
                errors.Add($"{dayPath}.weatherSummary is longer than 200 characters.");
            previousDate = day.Date;

            TimeOnly? previousEnd = null;
            for (var s = 0; s < day.Stops.Count; s++)
            {
                var stop = day.Stops[s];
                var stopPath = $"{dayPath}.stops[{s}]";

                if (string.IsNullOrWhiteSpace(stop.Name) || stop.Name.Length > 200)
                    errors.Add($"{stopPath}.name must be 1–200 characters.");
                if (stop.Latitude is < -90 or > 90 || stop.Longitude is < -180 or > 180)
                    errors.Add($"{stopPath} has invalid coordinates.");
                if (stop.DurationMinutes is < 1 or > 1440)
                    errors.Add($"{stopPath}.durationMinutes must be 1–1440.");
                if (stop.EstimatedCost < 0)
                    errors.Add($"{stopPath}.estimatedCost cannot be negative.");
                if (stop.Note?.Length > 1000)
                    errors.Add($"{stopPath}.note is longer than 1000 characters.");
                if (stop.ImageUrl?.Length > 1000)
                    errors.Add($"{stopPath}.imageUrl is longer than 1000 characters.");

                if (!TimeOnly.TryParseExact(stop.StartTime, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
                {
                    errors.Add($"{stopPath}.startTime \"{stop.StartTime}\" is not in {TimeFormat} format.");
                    continue;
                }
                if (previousEnd > start)
                    errors.Add($"{stopPath} starts at {start:HH:mm}, before the previous stop ends ({previousEnd:HH:mm}).");
                previousEnd = start.AddMinutes(stop.DurationMinutes);
            }
        }

        return errors;
    }

    // Call only when Validate returned no errors. Null when the agent made no plan.
    public static GeneratedTrip? ToTrip(AgentPlan plan) =>
        plan.Days.Count == 0
            ? null
            : new GeneratedTrip(
                plan.Title!,
                plan.City!,
                plan.Latitude!.Value,
                plan.Longitude!.Value,
                plan.LocalCurrency?.ToUpperInvariant() ?? "EUR",
                ToDays(plan));

    // The reverse of ToTrip: a saved trip in the same JSON shape the agent answers with,
    // so for a replan it can copy the unchanged parts and only change what the user asked for.
    public static AgentPlan FromTrip(TripDto trip) =>
        new(
            Message: "Current plan",
            Title: trip.Title,
            City: trip.City,
            Latitude: trip.Latitude,
            Longitude: trip.Longitude,
            LocalCurrency: trip.LocalCurrency,
            Days: trip.Days
                .OrderBy(d => d.Order)
                .Select(d => new AgentDay(
                    d.Date,
                    d.WeatherSummary,
                    d.Stops
                        .OrderBy(s => s.Order)
                        .Select(s => new AgentStop(
                            s.Name, s.Latitude, s.Longitude, s.Category,
                            s.StartTime.ToString(TimeFormat, CultureInfo.InvariantCulture),
                            s.DurationMinutes, s.Note, s.EstimatedCost, s.ImageUrl))
                        .ToList()))
                .ToList());

    private static List<DayDto> ToDays(AgentPlan plan) =>
        plan.Days.Select((day, d) => new DayDto(
                Id: null,
                Date: day.Date,
                Order: d + 1,
                WeatherSummary: day.WeatherSummary,
                Stops: day.Stops.Select((stop, s) => new StopDto(
                        Id: null,
                        Name: stop.Name,
                        Latitude: stop.Latitude,
                        Longitude: stop.Longitude,
                        Category: stop.Category,
                        StartTime: TimeOnly.ParseExact(stop.StartTime, TimeFormat, CultureInfo.InvariantCulture),
                        DurationMinutes: stop.DurationMinutes,
                        Note: stop.Note,
                        EstimatedCost: stop.EstimatedCost,
                        ImageUrl: stop.ImageUrl,
                        Order: s + 1))
                    .ToList()))
            .ToList();
}