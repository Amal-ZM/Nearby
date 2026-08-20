using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using Nearby.Infrastructure.Caching;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace Nearby.Infrastructure.Tests.Caching;

/// <summary>
/// Verifies the fail-open contract from plan.md §10 / constitution Principle XI directly:
/// a broken underlying Redis cache must never throw out of <see cref="RedisCacheService"/>.
/// This is the unit-level half of the coverage plan.md's Technical Risk #7 asks for; the other
/// half (an actual Redis-outage integration test through the real StackExchangeRedis-backed
/// <c>IDistributedCache</c>) belongs to the US2/US7 caching-decorator work (tasks.md T035, T063).
/// </summary>
public class RedisCacheServiceTests
{
    [Fact]
    public async Task GetAsync_WhenUnderlyingCacheThrows_ReturnsDefault_DoesNotThrow()
    {
        var brokenCache = Substitute.For<IDistributedCache>();
        brokenCache
            .GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("Redis is unreachable"));

        var service = new RedisCacheService(brokenCache, NullLogger<RedisCacheService>.Instance);

        var act = async () => await service.GetAsync<string>("some-key");

        (await act.Should().NotThrowAsync()).Which.Should().BeNull();
    }

    [Fact]
    public async Task SetAsync_WhenUnderlyingCacheThrows_DoesNotThrow()
    {
        var brokenCache = Substitute.For<IDistributedCache>();
        brokenCache
            .SetAsync(Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("Redis is unreachable"));

        var service = new RedisCacheService(brokenCache, NullLogger<RedisCacheService>.Instance);

        var act = async () => await service.SetAsync("some-key", "some-value", TimeSpan.FromMinutes(10));

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetAsync_ThenGetAsync_WithAWorkingCache_RoundTripsTheValue()
    {
        var store = new Dictionary<string, byte[]>();
        var workingCache = Substitute.For<IDistributedCache>();
        workingCache
            .When(c => c.SetAsync(Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>()))
            .Do(call => store[call.ArgAt<string>(0)] = call.ArgAt<byte[]>(1));
        workingCache
            .GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(store.TryGetValue(call.ArgAt<string>(0), out var bytes) ? bytes : null));

        var service = new RedisCacheService(workingCache, NullLogger<RedisCacheService>.Instance);

        await service.SetAsync("some-key", "some-value", TimeSpan.FromMinutes(10));
        var result = await service.GetAsync<string>("some-key");

        result.Should().Be("some-value");
    }
}
