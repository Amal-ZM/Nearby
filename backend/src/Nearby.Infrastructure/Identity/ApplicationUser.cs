using Microsoft.AspNetCore.Identity;

namespace Nearby.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity user (constitution Principle VI). Credential storage/hashing is
/// entirely managed by Identity; this class only adds the app-specific fields spec.md's User
/// entity needs beyond what Identity already provides.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = default!;

    public DateTime CreatedAt { get; set; }
}
