using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.DTOs.Agent;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Models;
using TripPlanner.Api.Repositories.Interfaces;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services;

public class TripService(ITripRepository tripRepository) : ITripService
{
    public const int MaxTripDays = 30;
    public const int MaxPromptLength = 2000;   // matches OriginalPrompt's HasMaxLength(2000)

    public Task<List<TripSummaryDto>> GetMyTripsAsync(Guid userId) =>
        tripRepository.GetSummariesAsync(userId);

    public async Task<TripDto> GetByIdAsync(int tripId, Guid userId)
    {
        var trip = await GetTripOrThrowAsync(tripId, userId);
        return trip.ToDto();
    }

    public async Task<TripDto> CreateAsync(CreateTripRequest request, Guid userId)
    {
        // Model validation guarantees the dates are set and StartDate <= EndDate
        var start = request.StartDate!.Value;
        var end = request.EndDate!.Value;

        var dayCount = end.DayNumber - start.DayNumber + 1;
        if (dayCount > MaxTripDays)
            throw new BadRequestException($"A trip can be at most {MaxTripDays} days long.");

        var trip = request.ToEntity(userId);

        for (var i = 0; i < dayCount; i++)
        {
            trip.Days.Add(new Day
            {
                Date = start.AddDays(i),
                Order = i + 1
            });
        }

        await tripRepository.AddAsync(trip);
        await tripRepository.SaveChangesAsync();

        return trip.ToDto();
    }

    // Saves a plan the agent produced. AgentPlanConverter has already validated it
    // (consecutive days, at most MaxTripDays, valid times and coordinates), so this only maps and saves.
    public async Task<TripDto> CreateFromPlanAsync(GeneratedTrip plan, string originalPrompt, Guid userId)
    {
        if (plan.Days.Count == 0)
            throw new BadRequestException("The plan has no days.");

        var trip = new Trip
        {
            Title = plan.Title,
            City = plan.City,
            OriginalPrompt = originalPrompt.Length <= MaxPromptLength
                ? originalPrompt
                : originalPrompt[..MaxPromptLength],
            UserId = userId
        };
        ApplyPlan(trip, plan);

        await tripRepository.AddAsync(trip);
        await tripRepository.SaveChangesAsync();

        return trip.ToDto();
    }

    // Replaces the whole itinerary with a new plan from the agent (replan).
    // Old days are deleted (their stops go with them by cascade), the plan's days are inserted as new rows.
    // OriginalPrompt, Preferences and CreatedAt stay as they were.
    public async Task<TripDto> ReplaceFromPlanAsync(int tripId, GeneratedTrip plan, Guid userId)
    {
        if (plan.Days.Count == 0)
            throw new BadRequestException("The plan has no days.");

        var trip = await GetTripOrThrowAsync(tripId, userId);

        tripRepository.RemoveDays(trip.Days.ToList());   // a copy, so EF never iterates the list it is changing; before ApplyPlan swaps the list
        ApplyPlan(trip, plan);

        await tripRepository.SaveChangesAsync();
        return trip.ToDto();
    }

    // The request is the full itinerary: any existing stop not included in it
    // (including stops of days left out of the request) is deleted.
    public async Task<TripDto> UpdateAsync(int tripId, UpdateTripRequest request, Guid userId)
    {
        var trip = await GetTripOrThrowAsync(tripId, userId);

        trip.Title = request.Title;

        var daysById = trip.Days.ToDictionary(d => d.Id);
        var stopsById = trip.Days.SelectMany(d => d.Stops).ToDictionary(s => s.Id);
        var keptStopIds = new HashSet<int>();

        foreach (var dayDto in request.Days)
        {
            // Days come from the trip dates, so the request may only refer to existing ones
            if (dayDto.Id is null || !daysById.TryGetValue(dayDto.Id.Value, out var day))
                throw new BadRequestException("Each day must refer to an existing day of this trip.");

            for (var i = 0; i < dayDto.Stops.Count; i++)
            {
                var stopDto = dayDto.Stops[i];
                var order = i + 1;   // the position in the list decides the order, not StopDto.Order

                if (stopDto.Id is int stopId)
                {
                    if (!stopsById.TryGetValue(stopId, out var stop))
                        throw new BadRequestException($"Stop {stopId} does not belong to this trip.");

                    UpdateStop(stop, stopDto, order);
                    stop.Day = day;   // moves the stop if it was dragged to another day
                    keptStopIds.Add(stopId);
                }
                else
                {
                    var newStop = stopDto.ToEntity();
                    newStop.Order = order;
                    day.Stops.Add(newStop);
                }
            }
        }

        // Stops that existed before but are missing from the request were deleted by the user
        var removed = stopsById.Values.Where(s => !keptStopIds.Contains(s.Id)).ToList();
        tripRepository.RemoveStops(removed);

        await tripRepository.SaveChangesAsync();

        // The tracked entity already reflects what was saved, including new stop ids
        return trip.ToDto();
    }

    public async Task DeleteAsync(int tripId, Guid userId)
    {
        // Days and stops are removed by the database cascade, so they don't need loading
        var trip = await tripRepository.GetAsync(tripId, userId)
                   ?? throw new NotFoundException($"Trip {tripId} not found.");

        tripRepository.Remove(trip);
        await tripRepository.SaveChangesAsync();
    }

    private async Task<Trip> GetTripOrThrowAsync(int tripId, Guid userId) =>
        await tripRepository.GetWithDetailsAsync(tripId, userId)
        ?? throw new NotFoundException($"Trip {tripId} not found.");

    // Trip fields that come from the agent's plan; shared by create and replan
    private static void ApplyPlan(Trip trip, GeneratedTrip plan)
    {
        trip.Title = plan.Title;
        trip.City = plan.City;
        trip.Latitude = plan.Latitude;
        trip.Longitude = plan.Longitude;
        trip.StartDate = plan.Days[0].Date;
        trip.EndDate = plan.Days[^1].Date;
        trip.LocalCurrency = plan.LocalCurrency;
        // DayDto/StopDto.ToEntity ignore ids, so everything is inserted as new rows
        trip.Days = plan.Days.Select(d => d.ToEntity()).ToList();
    }

    private static void UpdateStop(Stop stop, StopDto dto, int order)
    {
        stop.Name = dto.Name;
        stop.Latitude = dto.Latitude;
        stop.Longitude = dto.Longitude;
        stop.Category = dto.Category;
        stop.StartTime = dto.StartTime;
        stop.DurationMinutes = dto.DurationMinutes;
        stop.Note = dto.Note;
        stop.EstimatedCost = dto.EstimatedCost;
        stop.ImageUrl = dto.ImageUrl;
        stop.Order = order;
    }
}