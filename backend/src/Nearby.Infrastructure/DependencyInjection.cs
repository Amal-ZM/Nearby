using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nearby.Application.Abstractions;
using Nearby.Infrastructure.Auth;
using Nearby.Infrastructure.Caching;
using Nearby.Infrastructure.Identity;
using Nearby.Infrastructure.Persistence;

namespace Nearby.Infrastructure;

/// <summary>
/// Composition-root registration for the Infrastructure layer (plan.md §1). Called once from
/// <c>Nearby.Api</c>'s <c>Program.cs</c>. Grows incrementally as later tasks add Redis and
/// provider-adapter registrations.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddNearbyInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Missing required configuration value: ConnectionStrings:DefaultConnection.");

        services.AddDbContext<NearbyDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.UseNetTopologySuite()));

        // ASP.NET Core Identity owns all credential storage/hashing (constitution Principle VI —
        // no custom password storage anywhere in this codebase). Password policy matches the
        // spec's FR-001a requirement exactly: >=8 chars, >=1 upper, >=1 lower, >=1 digit; no
        // special-character requirement was specified, so none is enforced.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<NearbyDbContext>();
        // Note: AddDefaultTokenProviders() is intentionally omitted — nothing in spec.md's scope
        // (password reset, email confirmation) needs Identity's token providers yet. Add it if
        // one of those features is scoped in later.

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();

        // Redis cache (plan.md §10, constitution Principle XI) — not yet consumed by any use
        // case; wired here so it is available for the caching decorators added in US2/US3
        // (tasks.md T035, T043).
        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException(
                "Missing required configuration value: ConnectionStrings:Redis.");

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "nearby:";
        });
        services.AddSingleton<ICacheService, RedisCacheService>();

        return services;
    }
}
