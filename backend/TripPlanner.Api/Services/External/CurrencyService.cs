using System.Net;
using Microsoft.Extensions.Caching.Memory;
using TripPlanner.Api.DTOs.Currency;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.External;

public class CurrencyService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<CurrencyService> logger) : ICurrencyService
{
    // ECB publishes new rates once per working day
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(12);

    public async Task<CurrencyConversionDto> ConvertAsync(
        decimal amount, string from, string to, CancellationToken ct = default)
    {
        from = from.ToUpperInvariant();
        to = to.ToUpperInvariant();

        // Frankfurter answers 422 for a same-currency pair, so skip the call
        if (from == to)
            return new CurrencyConversionDto(from, to, amount, 1m, amount, DateOnly.FromDateTime(DateTime.UtcNow));

        // Cache the rate, not the result – every amount for this pair shares one entry
        var rate = await cache.GetOrCreateAsync($"currency:{from}:{to}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Currency cache miss for {From}->{To}, calling Frankfurter", from, to);

            FrankfurterResponse? data;
            try
            {
                data = await http.GetFromJsonAsync<FrankfurterResponse>($"v1/latest?base={from}&symbols={to}", ct);
            }
            // Frankfurter answers 404 for unknown currencies (it only covers ~30 ECB currencies)
            catch (ExternalServiceException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                throw new BadRequestException($"Currency {from} or {to} is not supported.");
            }

            if (data?.Rates is null || !data.Rates.TryGetValue(to, out var value))
                throw new ExternalServiceException("Frankfurter returned no rate.");

            return new RateInfo(value, data.Date);
        });

        return new CurrencyConversionDto(
            From: from,
            To: to,
            Amount: amount,
            Rate: rate!.Rate,
            Converted: Math.Round(amount * rate.Rate, 2),
            RateDate: rate.Date);
    }

    private record RateInfo(decimal Rate, DateOnly Date);

    // Shape of Frankfurter's response – used only inside this service
    private record FrankfurterResponse(DateOnly Date, Dictionary<string, decimal>? Rates);
}