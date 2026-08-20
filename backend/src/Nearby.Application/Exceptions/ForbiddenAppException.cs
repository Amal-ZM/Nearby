namespace Nearby.Application.Exceptions;

/// <summary>
/// Thrown when an authenticated caller attempts to act on another user's data
/// (spec FR-018, e.g., another user's review or favorite). Maps to HTTP 403.
/// </summary>
public class ForbiddenAppException : AppException
{
    public override int StatusCode => 403;

    public override string ErrorCode { get; }

    public ForbiddenAppException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
