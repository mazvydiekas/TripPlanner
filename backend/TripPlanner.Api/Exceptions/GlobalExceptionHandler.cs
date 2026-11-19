using System.ClientModel;
using Google.GenAI;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TripPlanner.Api.Exceptions;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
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
            ClientResultException { Status: 429 } => (StatusCodes.Status503ServiceUnavailable, "AI service rate limit reached"),
            ClientResultException => (StatusCodes.Status502BadGateway, "AI service error"),
            ApiException { StatusCode: 429 } => (StatusCodes.Status503ServiceUnavailable, "AI service rate limit reached"),
            ApiException => (StatusCodes.Status502BadGateway, "AI service error"),
            _                   => (StatusCodes.Status500InternalServerError, "Server error")
        };

        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            // ClientResultException's own message is just "Service request failed.", so give a clearer one
            Detail = exception switch
            {
                ClientResultException { Status: 429 } => "Too many AI requests. Wait a minute and try again.",
                ClientResultException => "The AI service returned an error.",
                ApiException { StatusCode: 429 } => "Too many AI requests. Wait a minute and try again.",
                ApiException => "The AI service returned an error.",
                _ when status == StatusCodes.Status500InternalServerError => null,
                _ => exception.Message
            }
        }, cancellationToken);

        return true;
    }
}