namespace Nearby.Infrastructure.Auth;

/// <summary>
/// EF Core storage row for a refresh token (plan.md §6, research.md #7). Only the SHA-256 hash
/// of the token is stored — never the raw value — so a database read alone cannot be used to
/// impersonate a user.
/// </summary>
public class RefreshTokenEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = default!;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    /// <summary>Set when this token was rotated, linking to its replacement's hash — lets reuse
    /// of an already-rotated token be detected and the whole chain revoked.</summary>
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAtUtc is null && DateTime.UtcNow < ExpiresAtUtc;
}
