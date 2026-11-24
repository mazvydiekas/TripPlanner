using System.ClientModel;
using Anthropic.Exceptions;
using Google.GenAI;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TripPlanner.Api.Exceptions;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = ToProblemDetails(exception);

        if (problem.Status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }

    // Also used by streaming endpoints: once a stream has started, the status code can't change,
    // so they send this as an "error" event instead
    public static ProblemDetails ToProblemDetails(Exception exception)
    {
        var (status, title) = exception switch
        {
            NotFoundException   => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException   => (StatusCodes.Status409Conflict, "Conflict"),
            BadRequestException => (StatusCodes.Status400BadRequest, "Bad request"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ExternalServiceException => (StatusCodes.Status503ServiceUnavailable, "External service unavailable"),
            AgentOutputException => (StatusCodes.Status502BadGateway, "Invalid AI plan"),
            TaskCanceledException { InnerException: TimeoutException } => (StatusCodes.Status504GatewayTimeout, "External service timed out"),
            // Anthropic: specific types first, AnthropicApiException is their base class
            AnthropicRateLimitException => (StatusCodes.Status503ServiceUnavailable, "AI service rate limit reached"),
            AnthropicOverloadedException or AnthropicServiceUnavailableException or Anthropic5xxException
                => (StatusCodes.Status503ServiceUnavailable, "AI service is busy"),
            AnthropicApiException => (StatusCodes.Status502BadGateway, "AI service error"),
            ClientResultException { Status: 429 } => (StatusCodes.Status503ServiceUnavailable, "AI service rate limit reached"),
            ClientResultException { Status: 503 } => (StatusCodes.Status503ServiceUnavailable, "AI service is busy"),
            ClientResultException => (StatusCodes.Status502BadGateway, "AI service error"),
            ApiException { StatusCode: 429 } => (StatusCodes.Status503ServiceUnavailable, "AI service rate limit reached"),
            ApiException { StatusCode: 503 } => (StatusCodes.Status503ServiceUnavailable, "AI service is busy"),
            ApiException => (StatusCodes.Status502BadGateway, "AI service error"),
            _                   => (StatusCodes.Status500InternalServerError, "Server error")
        };

        return new ProblemDetails
        {
            Status = status,
            Title = title,
            // The SDK exceptions' own messages are technical ("Service request failed."...), so give clearer ones
            Detail = exception switch
            {
                AnthropicRateLimitException => "Too many AI requests. Wait a minute and try again.",
                AnthropicOverloadedException or AnthropicServiceUnavailableException or Anthropic5xxException
                    => "The AI service is overloaded right now. Try again in a minute.",
                AnthropicApiException => "The AI service returned an error.",
                ClientResultException { Status: 429 } => "Too many AI requests. Wait a minute and try again.",
                ClientResultException { Status: 503 } => "The AI service is overloaded right now. Try again in a minute.",
                ClientResultException => "The AI service returned an error.",
                ApiException { StatusCode: 429 } => "Too many AI requests. Wait a minute and try again.",
                ApiException { StatusCode: 503 } => "The AI service is overloaded right now. Try again in a minute.",
                ApiException => "The AI service returned an error.",
                _ when status == StatusCodes.Status500InternalServerError => null,
                _ => exception.Message
            }
        };
    }
}