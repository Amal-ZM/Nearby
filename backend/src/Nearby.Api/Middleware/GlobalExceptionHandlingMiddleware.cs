using System.Text.Json;
using Nearby.Application.Exceptions;

namespace Nearby.Api.Middleware;

/// <summary>
/// Catches every unhandled exception and translates it into the single standard error shape
/// (plan.md §11, spec FR-022/FR-023). Registered immediately after
/// <see cref="CorrelationIdMiddleware"/> so every error response carries a correlation id.
///
/// <see cref="AppException"/> subclasses are "expected" failures a use case threw deliberately —
/// their message is safe to return to the client. Anything else is treated as unexpected and
/// NEVER exposes its message, type, or stack trace to the client (only a generic message and the
/// correlation id, which the caller can use to look up the full detail in server-side logs).
/// </summary>
public class GlobalExceptionHandlingMiddleware
{
    private const string UnexpectedErrorCode = "INTERNAL_ERROR";
    private const string UnexpectedErrorMessage =
        "An unexpected error occurred. Please try again, and reference the correlation id if you contact support.";

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            var correlationId = context.GetCorrelationId();
            var response = BuildResponse(exception, correlationId);

            if (exception is AppException)
            {
                _logger.LogWarning(
                    exception,
                    "Request failed with a known application error {ErrorCode} ({StatusCode}). CorrelationId={CorrelationId}",
                    response.ErrorCode,
                    response.Status,
                    correlationId);
            }
            else
            {
                _logger.LogError(
                    exception,
                    "Request failed with an unhandled exception. CorrelationId={CorrelationId}",
                    correlationId);
            }

            context.Response.Clear();
            context.Response.StatusCode = response.Status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync(
                JsonSerializer.Serialize(response, SerializerOptions),
                context.RequestAborted);
        }
    }

    private static ApiErrorResponse BuildResponse(Exception exception, string correlationId)
    {
        if (exception is AppException appException)
        {
            return new ApiErrorResponse
            {
                Title = appException.GetType().Name,
                Status = appException.StatusCode,
                Detail = appException.Message,
                ErrorCode = appException.ErrorCode,
                CorrelationId = correlationId,
            };
        }

        return new ApiErrorResponse
        {
            Title = "Internal Server Error",
            Status = StatusCodes.Status500InternalServerError,
            Detail = UnexpectedErrorMessage,
            ErrorCode = UnexpectedErrorCode,
            CorrelationId = correlationId,
        };
    }
}
