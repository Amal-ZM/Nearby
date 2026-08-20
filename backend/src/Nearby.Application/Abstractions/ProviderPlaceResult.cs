namespace Nearby.Application.Abstractions;

/// <summary>
/// One place as returned by <see cref="IPlaceSearchProvider"/>, before it has been upserted into
/// the local <c>Place</c> table (plan.md §8). Provider-agnostic — no vendor-specific fields.
/// </summary>
/// <param name="ProviderPlaceId">The provider's own identifier for this place, used for the
/// local upsert key together with the provider name (data-model.md).</param>
/// <param name="Name">The place's display name.</param>
/// <param name="Address">A human-readable address.</param>
/// <param name="Coordinate">The place's geographic location.</param>
/// <param name="CategoryKey">The Nearby category key (e.g., "supermarket") this result was
/// searched for.</param>
public record ProviderPlaceResult(
    string ProviderPlaceId,
    string Name,
    string Address,
    GeoCoordinate Coordinate,
    string CategoryKey);
