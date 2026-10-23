using TripPlanner.Api.DTOs.Currency;

namespace TripPlanner.Api.Services.Interfaces;

public interface ICurrencyService
{
    Task<CurrencyConversionDto> ConvertAsync(decimal amount, string from, string to, CancellationToken ct = default);
}