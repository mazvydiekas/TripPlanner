using System.Net;
using TripPlanner.Api.Exceptions;

namespace TripPlanner.Api.Services.External;

public class ExternalApiErrorHandler(ILogger<ExternalApiErrorHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var host = request.RequestUri?.Host ?? "external service";

        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "{Host} is unreachable", host);
            throw new ExternalServiceException($"{host} is unreachable. Try again later.");
        }

        if (response.IsSuccessStatusCode)
            return response;

        logger.LogWarning("{Host} returned {StatusCode}", host, (int)response.StatusCode);

        throw response.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => new ExternalServiceException($"{host} request limit reached. Try again later."),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new ExternalServiceException($"{host} rejected the API key."),
            _ => new ExternalServiceException($"{host} returned an error ({(int)response.StatusCode}).")
        };
    }
}
