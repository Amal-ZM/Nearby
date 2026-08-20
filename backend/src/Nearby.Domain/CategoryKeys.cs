namespace Nearby.Domain;

/// <summary>
/// Stable, well-known category keys seeded at Foundational time (spec FR-007). Additional
/// categories may be added later as plain data rows without touching this list (spec FR-028).
/// </summary>
public static class CategoryKeys
{
    public const string Supermarket = "supermarket";
    public const string Pharmacy = "pharmacy";
    public const string Nursery = "nursery";
    public const string School = "school";
}
