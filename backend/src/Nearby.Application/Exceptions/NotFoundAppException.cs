namespace Nearby.Application.Exceptions;

/// <summary>
/// Thrown when a requested resource does not exist. Maps to HTTP 404.
/// </summary>
public class NotFoundAppException : AppException
{
    public override int StatusCode => 404;

    public override string ErrorCode { get; }

    public NotFoundAppException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
