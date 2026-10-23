namespace TripPlanner.Api.DTOs.Currency;

public record CurrencyConversionDto(
    string From,
    string To,
    decimal Amount,
    decimal Rate,
    decimal Converted,
    DateOnly RateDate);