using Nearby.Application.Abstractions;
using Nearby.Application.Exceptions;

namespace Nearby.TestSupport;

/// <summary>
/// In-memory <see cref="IPlaceSearchProvider"/> test double (plan.md §7, §14). No network calls,
/// deterministic, seeded by default from <see cref="FakeProviderSeedData"/>. Supports simulating
/// a provider outage so tests can exercise the FR-025 error path and the Redis fail-open path
/// (plan.md Technical Risk #7) without any real external dependency.
/// </summary>
public class FakePlaceSearchProvider : IPlaceSearchProvider
{
    private readonly List<ProviderPlaceResult> _places;

    public bool SimulateOutage { get; set; }

    public FakePlaceSearchProvider(IEnumerable<ProviderPlaceResult>? seedPlaces = null)
    {
        _places = new List<ProviderPlaceResult>(seedPlaces ?? FakeProviderSeedData.DefaultPlaces);
    }

    public void AddPlace(ProviderPlaceResult place) => _places.Add(place);

    public Task<IReadOnlyList<ProviderPlaceResult>> SearchNearbyAsync(
        GeoCoordinate center,
        string categoryKey,
        double radiusKm,
        CancellationToken cancellationToken = default)
    {
        if (SimulateOutage)
        {
            throw new ServiceUnavailableAppException(
                "PLACE_PROVIDER_UNAVAILABLE",
                "The location/place data source is temporarily unavailable.");
        }

        IReadOnlyList<ProviderPlaceResult> matches = _places
            .Where(p => string.Equals(p.CategoryKey, categoryKey, StringComparison.OrdinalIgnoreCase))
            .Where(p => HaversineDistance.Kilometers(center, p.Coordinate) <= radiusKm)
            .ToList();

        return Task.FromResult(matches);
    }
}
