namespace Nearby.Application.Abstractions;

public record IssuedRefreshToken(string Value, DateTime ExpiresAtUtc);

public enum RefreshTokenValidationResult
{
    Valid,
    NotFound,
    Expired,
    Revoked,
}

public record RefreshTokenValidation(RefreshTokenValidationResult Result, Guid? UserId);

/// <summary>
/// Stores and validates rotating refresh tokens (plan.md §6, research.md #7): each successful
/// use rotates the token, and presenting an already-rotated (reused) token revokes the entire
/// chain. Application depends only on this interface; hashing/storage details live in
/// Infrastructure.
/// </summary>
public interface IRefreshTokenStore
{
    Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates <paramref name="rawToken"/> and, if valid, rotates it (revokes it and issues a
    /// replacement) in the same operation. Reuse of an already-rotated token revokes the whole
    /// chain for that user and reports <see cref="RefreshTokenValidationResult.Revoked"/>.
    /// </summary>
    Task<(RefreshTokenValidation Validation, IssuedRefreshToken? Rotated)> ValidateAndRotateAsync(
        string rawToken,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(string rawToken, CancellationToken cancellationToken = default);
}
