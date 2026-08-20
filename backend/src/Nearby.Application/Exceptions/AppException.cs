namespace Nearby.Application.Exceptions;

/// <summary>
/// Base type for exceptions a use case throws deliberately to signal a specific, expected
/// failure (as opposed to an unhandled/unexpected exception). The global exception-handling
/// middleware (plan.md §11) maps these to their <see cref="StatusCode"/> and <see cref="ErrorCode"/>
/// with the thrown message as the response's <c>detail</c>; anything that is NOT an
/// <see cref="AppException"/> is treated as unexpected and never exposes its message to the
/// client (spec FR-022).
/// </summary>
public abstract class AppException : Exception
{
    public abstract int StatusCode { get; }

    public abstract string ErrorCode { get; }

    protected AppException(string message)
        : base(message)
    {
    }
}
