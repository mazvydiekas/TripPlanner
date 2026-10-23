using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Currency;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CurrencyController(ICurrencyService currencyService) : ControllerBase
{
    [HttpGet("convert")]
    public async Task<ActionResult<CurrencyConversionDto>> Convert(
        [FromQuery] decimal amount,
        [FromQuery] string from,
        [FromQuery] string to,
        CancellationToken ct)
        {
            if (amount < 0)
                throw new BadRequestException("Amount cannot be negative.");

            if (!IsCurrencyCode(from) || !IsCurrencyCode(to))
                throw new BadRequestException("Currencies must be 3-letter codes, e.g. EUR.");

            return Ok(await currencyService.ConvertAsync(amount, from, to, ct));
        }

    private static bool IsCurrencyCode(string? code) =>
        code is { Length: 3 } && code.All(char.IsAsciiLetter);
}