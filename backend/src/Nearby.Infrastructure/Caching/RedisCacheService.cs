using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Nearby.Application.Abstractions;

namespace Nearby.Infrastructure.Caching;

/// <summary>
/// <see cref="ICacheService"/> backed by Redis via <see cref="IDistributedCache"/> (plan.md §10).
/// Every operation is wrapped so a Redis outage degrades to "always miss" / "write is a no-op"
/// rather than surfacing as a user-facing error (constitution Principle XI). This is the
/// component plan.md's Technical Risk #7 flags as needing integration-test coverage of the
/// failure path specifically — not just the happy path — once story work exercises it.
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCacheService> _logger;
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var bytes = await _cache.GetAsync(key, cancellationToken);
            if (bytes is null)
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(bytes, SerializerOptions);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Cache read failed for key {CacheKey}; falling back to a live lookup (fail-open).",
                key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value, SerializerOptions);
            await _cache.SetAsync(
                key,
                bytes,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Cache write failed for key {CacheKey}; continuing without caching it.", key);
        }
    }
}
