namespace Nearby.Api.Middleware;

public static class HttpContextExtensions
{
    /// <summary>
    /// Retrieves the correlation id set by <see cref="CorrelationIdMiddleware"/> for this
    /// request. Falls back to a freshly generated id only if the middleware somehow did not run
    /// (defensive — should not happen given pipeline ordering in Program.cs).
    /// </summary>
    public static string GetCorrelationId(this HttpContext context)
    {
        return context.Items.TryGetValue(CorrelationIdMiddleware.ItemsKey, out var value)
            && value is string correlationId
            ? correlationId
            : Guid.NewGuid().ToString();
    }
}
