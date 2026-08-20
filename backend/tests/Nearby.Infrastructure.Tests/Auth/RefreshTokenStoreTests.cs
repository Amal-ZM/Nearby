using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nearby.Application.Abstractions;
using Nearby.Infrastructure.Auth;
using Nearby.Infrastructure.Persistence;
using Xunit;

namespace Nearby.Infrastructure.Tests.Auth;

/// <summary>
/// Exercises the rotation/reuse-detection logic from plan.md §6 / research.md #7 against an
/// EF Core InMemory database — fast and appropriate here since none of this logic touches the
/// SQL Server spatial features that InMemory can't represent (that coverage lives in
/// PlaceRepositorySpatialTests, tasks.md T031).
/// </summary>
public class RefreshTokenStoreTests : IDisposable
{
    private readonly NearbyDbContext _db;
    private readonly RefreshTokenStore _store;

    public RefreshTokenStoreTests()
    {
        var options = new DbContextOptionsBuilder<NearbyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new NearbyDbContext(options);

        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "test-issuer",
            Audience = "test-audience",
            SigningKey = "test-signing-key-not-a-real-secret",
            RefreshTokenLifetimeDays = 7,
        });
        _store = new RefreshTokenStore(_db, jwtOptions);
    }

    [Fact]
    public async Task IssueAsync_ReturnsAToken_ThatValidatesSuccessfully()
    {
        var userId = Guid.NewGuid();
        var issued = await _store.IssueAsync(userId);

        var (validation, rotated) = await _store.ValidateAndRotateAsync(issued.Value);

        validation.Result.Should().Be(RefreshTokenValidationResult.Valid);
        validation.UserId.Should().Be(userId);
        rotated.Should().NotBeNull();
        rotated!.Value.Should().NotBe(issued.Value);
    }

    [Fact]
    public async Task ValidateAndRotateAsync_WithUnknownToken_ReturnsNotFound()
    {
        var (validation, rotated) = await _store.ValidateAndRotateAsync("a-token-that-was-never-issued");

        validation.Result.Should().Be(RefreshTokenValidationResult.NotFound);
        rotated.Should().BeNull();
    }

    [Fact]
    public async Task ValidateAndRotateAsync_ReusingAnAlreadyRotatedToken_RevokesTheWholeChain()
    {
        var userId = Guid.NewGuid();
        var original = await _store.IssueAsync(userId);
        var (_, firstRotation) = await _store.ValidateAndRotateAsync(original.Value);
        firstRotation.Should().NotBeNull();

        // Reuse the ORIGINAL token again — this is the replay scenario.
        var (replayValidation, replayRotated) = await _store.ValidateAndRotateAsync(original.Value);

        replayValidation.Result.Should().Be(RefreshTokenValidationResult.Revoked);
        replayRotated.Should().BeNull();

        // The legitimately-rotated successor must now be revoked too (whole chain, not just
        // the reused token) — attempting to use it should now fail.
        var (successorValidation, _) = await _store.ValidateAndRotateAsync(firstRotation!.Value);
        successorValidation.Result.Should().Be(RefreshTokenValidationResult.Revoked);
    }

    [Fact]
    public async Task ValidateAndRotateAsync_WithExpiredToken_ReturnsExpired()
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "test-issuer",
            Audience = "test-audience",
            SigningKey = "test-signing-key-not-a-real-secret",
            RefreshTokenLifetimeDays = 0,
        });
        var expiringStore = new RefreshTokenStore(_db, jwtOptions);
        var userId = Guid.NewGuid();
        var issued = await expiringStore.IssueAsync(userId);

        // RefreshTokenLifetimeDays = 0 means ExpiresAtUtc == issue time; advancing real time
        // isn't possible here, so directly assert against a token whose expiry has already
        // passed by adjusting it through the DbContext.
        var entity = await _db.Set<RefreshTokenEntity>().FirstAsync();
        entity.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await _db.SaveChangesAsync();

        var (validation, rotated) = await expiringStore.ValidateAndRotateAsync(issued.Value);

        validation.Result.Should().Be(RefreshTokenValidationResult.Expired);
        rotated.Should().BeNull();
    }

    public void Dispose() => _db.Dispose();
}
