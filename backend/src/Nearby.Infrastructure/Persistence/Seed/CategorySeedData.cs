using Nearby.Domain;

namespace Nearby.Infrastructure.Persistence.Seed;

/// <summary>
/// Fixed-GUID seed data for the four launch categories (spec FR-007). IDs are hard-coded so the
/// EF Core migration is deterministic and idempotent across environments. New categories
/// (spec FR-028) are added as ordinary data rows, not by editing this seed list.
/// </summary>
public static class CategorySeedData
{
    public static readonly Category[] SeedCategories =
    [
        new(Guid.Parse("8a9f6a2e-2a2c-4a7e-9a3d-000000000001"), CategoryKeys.Supermarket, "Supermarket"),
        new(Guid.Parse("8a9f6a2e-2a2c-4a7e-9a3d-000000000002"), CategoryKeys.Pharmacy, "Pharmacy"),
        new(Guid.Parse("8a9f6a2e-2a2c-4a7e-9a3d-000000000003"), CategoryKeys.Nursery, "Nursery"),
        new(Guid.Parse("8a9f6a2e-2a2c-4a7e-9a3d-000000000004"), CategoryKeys.School, "School"),
    ];
}
