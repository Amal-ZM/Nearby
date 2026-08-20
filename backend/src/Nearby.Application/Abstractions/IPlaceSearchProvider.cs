namespace Nearby.Application.Abstractions;

/// <summary>
/// Port to an external location/place data source (plan.md §7, constitution Principle XII).
/// Application and Domain depend only on this interface — no vendor SDK types, request shapes,
/// or API keys appear above the Infrastructure layer. The concrete adapter (and which
/// commercial provider it targets) is an Infrastructure-layer, developer-approved decision
/// (plan.md "Decisions Requiring Developer Approval" #1), not an architectural one.
///
/// Implementations MUST throw
/// <see cref="Nearby.Application.Exceptions.ServiceUnavailableAppException"/> (not let a raw
/// HTTP/network exception escape) when the underlying provider is unreachable, slow, or erroring
/// (spec FR-025).
/// </summary>
public interface IPlaceSearchProvider
{
    /// <summary>
    /// Searches for places of the given category within <paramref name="radiusKm"/> of
    /// <paramref name="center"/>. Radius is always one of the spec FR-008 preset values.
    /// </summary>
    Task<IReadOnlyList<ProviderPlaceResult>> SearchNearbyAsync(
        GeoCoordinate center,
        string categoryKey,
        double radiusKm,
        CancellationToken cancellationToken = default);
}
