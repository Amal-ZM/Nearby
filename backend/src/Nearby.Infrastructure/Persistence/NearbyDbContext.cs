using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nearby.Domain;
using Nearby.Infrastructure.Auth;
using Nearby.Infrastructure.Identity;
using Nearby.Infrastructure.Persistence.Seed;

namespace Nearby.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for SQL Server (plan.md §4). Configured with NetTopologySuite spatial
/// support at registration time (see DependencyInjection.cs) so <c>Place.Location</c> can use
/// the <c>geography</c> column type once the Place entity is introduced (T033).
///
/// Entities are added incrementally per Clean Architecture story phase, not all up front:
/// Category is the only domain entity present at Foundational time; Place/Review/Favorite are
/// added in T033/T056/T071 along with their own migrations.
/// </summary>
public class NearbyDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public NearbyDbContext(DbContextOptions<NearbyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>(category =>
        {
            category.ToTable("Categories");
            category.HasKey(c => c.Id);
            category.Property(c => c.Key).IsRequired().HasMaxLength(64);
            category.Property(c => c.DisplayName).IsRequired().HasMaxLength(128);
            category.HasIndex(c => c.Key).IsUnique();
            category.HasData(CategorySeedData.SeedCategories);
        });

        builder.Entity<RefreshTokenEntity>(token =>
        {
            token.ToTable("RefreshTokens");
            token.HasKey(t => t.Id);
            token.Property(t => t.TokenHash).IsRequired().HasMaxLength(128);
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.HasIndex(t => t.UserId);
            token.Ignore(t => t.IsActive);
        });
    }
}
