namespace Nearby.Application.Abstractions;

/// <summary>
/// A pure caching optimization port (plan.md §10, constitution Principle XI) — never a system of
/// record. Implementations MUST be fail-open: any failure reading or writing the underlying
/// cache is caught and logged internally, never thrown to the caller. Callers can always treat a
/// miss/failed write as "compute it live" and remain correct, only slower.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default);
}
