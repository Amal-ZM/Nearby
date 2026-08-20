namespace Nearby.Application.Exceptions;

/// <summary>
/// Thrown when an external dependency (e.g., the location/place provider) is unavailable
/// (spec FR-025). Maps to HTTP 503.
/// </summary>
public class ServiceUnavailableAppException : AppException
{
    public override int StatusCode => 503;

    public override string ErrorCode { get; }

    public ServiceUnavailableAppException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
