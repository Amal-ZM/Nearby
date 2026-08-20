namespace Nearby.Domain;

/// <summary>
/// An extensible classification for places (spec FR-007, FR-028). Stored as data, not an enum,
/// so new categories can be added without a schema change.
/// </summary>
public class Category
{
    public Guid Id { get; private set; }

    public string Key { get; private set; } = default!;

    public string DisplayName { get; private set; } = default!;

    private Category()
    {
    }

    public Category(Guid id, string key, string displayName)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Category key is required.", nameof(key));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Category display name is required.", nameof(displayName));
        }

        Id = id;
        Key = key;
        DisplayName = displayName;
    }
}
