namespace Nearby.Application.Abstractions;

public record AccessToken(string Value, DateTime ExpiresAtUtc);

/// <summary>
/// Issues short-lived JWT access tokens (plan.md §6, research.md #7). Application depends only
/// on this interface — no JWT library types cross above Infrastructure.
/// </summary>
public interface IJwtTokenService
{
    AccessToken GenerateAccessToken(Guid userId, string email);
}
