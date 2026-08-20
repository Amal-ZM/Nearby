using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nearby.Application.Abstractions;
using Nearby.Infrastructure.Persistence;

namespace Nearby.Infrastructure.Auth;

/// <summary>
/// EF Core-backed <see cref="IRefreshTokenStore"/> (plan.md §6, research.md #7). Only a SHA-256
/// hash of each token is ever persisted. Reuse of an already-rotated token revokes every active
/// token for that user (replay detection) rather than just the one presented.
/// </summary>
public class RefreshTokenStore : IRefreshTokenStore
{
    private readonly NearbyDbContext _db;
    private readonly JwtOptions _options;

    public RefreshTokenStore(NearbyDbContext db, IOptions<JwtOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var raw = GenerateRawToken();
        var expiresAtUtc = DateTime.UtcNow.AddDays(_options.RefreshTokenLifetimeDays);

        _db.Set<RefreshTokenEntity>().Add(new RefreshTokenEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = Hash(raw),
            ExpiresAtUtc = expiresAtUtc,
            CreatedAtUtc = DateTime.UtcNow,
        });

        await _db.SaveChangesAsync(cancellationToken);
        return new IssuedRefreshToken(raw, expiresAtUtc);
    }

    public async Task<(RefreshTokenValidation Validation, IssuedRefreshToken? Rotated)> ValidateAndRotateAsync(
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        var hash = Hash(rawToken);
        var existing = await _db.Set<RefreshTokenEntity>()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (existing is null)
        {
            return (new RefreshTokenValidation(RefreshTokenValidationResult.NotFound, null), null);
        }

        if (existing.RevokedAtUtc is not null)
        {
            // Reuse of an already-rotated/revoked token: treat as a replay and revoke the
            // whole chain for this user (research.md #7).
            await RevokeAllForUserAsync(existing.UserId, cancellationToken);
            return (new RefreshTokenValidation(RefreshTokenValidationResult.Revoked, existing.UserId), null);
        }

        if (DateTime.UtcNow >= existing.ExpiresAtUtc)
        {
            return (new RefreshTokenValidation(RefreshTokenValidationResult.Expired, existing.UserId), null);
        }

        var rotated = await IssueAsync(existing.UserId, cancellationToken);
        existing.RevokedAtUtc = DateTime.UtcNow;
        existing.ReplacedByTokenHash = Hash(rotated.Value);
        await _db.SaveChangesAsync(cancellationToken);

        return (new RefreshTokenValidation(RefreshTokenValidationResult.Valid, existing.UserId), rotated);
    }

    public async Task RevokeAsync(string rawToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(rawToken);
        var existing = await _db.Set<RefreshTokenEntity>()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (existing is not null && existing.RevokedAtUtc is null)
        {
            existing.RevokedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var active = await _db.Set<RefreshTokenEntity>()
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in active)
        {
            token.RevokedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateRawToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
