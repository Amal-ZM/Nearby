namespace Nearby.Api.Middleware;

/// <summary>
/// RFC 9457 <c>application/problem+json</c> shape extended with <c>errorCode</c> and
/// <c>correlationId</c> — matches the <c>Error</c> schema in contracts/openapi.yaml exactly
/// (research.md #9, plan.md §11). This is the ONLY error shape any endpoint returns.
/// </summary>
public class ApiErrorResponse
{
    public string Type { get; init; } = "about:blank";

    public required string Title { get; init; }

    public required int Status { get; init; }

    public required string Detail { get; init; }

    public required string ErrorCode { get; init; }

    public required string CorrelationId { get; init; }
}
