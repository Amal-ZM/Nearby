namespace Nearby.Infrastructure.Auth;

/// <summary>
/// Bound from the "Jwt" configuration section. <see cref="SigningKey"/> is never committed to
/// source control (constitution Principle XVII) — set via `dotnet user-secrets set Jwt:SigningKey
/// &lt;value&gt;` locally, or an environment variable / secrets manager in deployed environments.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public required string Issuer { get; set; }

    public required string Audience { get; set; }

    public required string SigningKey { get; set; }

    public int AccessTokenLifetimeMinutes { get; set; } = 15;

    public int RefreshTokenLifetimeDays { get; set; } = 7;
}
