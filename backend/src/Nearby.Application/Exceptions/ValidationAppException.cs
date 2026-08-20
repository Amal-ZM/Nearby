namespace Nearby.Application.Exceptions;

/// <summary>
/// Thrown when caller-supplied input fails validation (spec FR-027). Maps to HTTP 400.
/// </summary>
public class ValidationAppException : AppException
{
    public override int StatusCode => 400;

    public override string ErrorCode { get; }

    public ValidationAppException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
