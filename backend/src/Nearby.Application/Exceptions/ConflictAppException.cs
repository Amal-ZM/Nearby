namespace Nearby.Application.Exceptions;

/// <summary>
/// Thrown when a request conflicts with existing state (e.g., duplicate email). Maps to HTTP 409.
/// </summary>
public class ConflictAppException : AppException
{
    public override int StatusCode => 409;

    public override string ErrorCode { get; }

    public ConflictAppException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
