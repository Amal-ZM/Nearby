using Nearby.Application.Abstractions;
using Nearby.Domain;

namespace Nearby.TestSupport;

/// <summary>
/// Default seed data for <see cref="FakePlaceSearchProvider"/>/<see cref="FakeGeocodingProvider"/>
/// — at least one place per launch category near a single known reference point, so tests and
/// quickstart.md scenarios have deterministic, network-free data to search against.
/// </summary>
public static class FakeProviderSeedData
{
    /// <summary>Reference point all default seed places are near (an arbitrary fixed location).</summary>
    public static readonly GeoCoordinate ReferencePoint = new(40.7128, -74.0060);

    public static readonly IReadOnlyList<ProviderPlaceResult> DefaultPlaces =
    [
        new("fake-supermarket-1", "Fake Supermarket", "1 Fake St", Offset(ReferencePoint, 0.5, 0.5), CategoryKeys.Supermarket),
        new("fake-pharmacy-1", "Fake Pharmacy", "2 Fake St", Offset(ReferencePoint, 1.0, -0.5), CategoryKeys.Pharmacy),
        new("fake-nursery-1", "Fake Nursery", "3 Fake St", Offset(ReferencePoint, -0.5, 1.0), CategoryKeys.Nursery),
        new("fake-school-1", "Fake School", "4 Fake St", Offset(ReferencePoint, -1.0, -1.0), CategoryKeys.School),
    ];

    public static readonly IReadOnlyDictionary<string, IReadOnlyList<GeocodeCandidate>> DefaultGeocodeCandidates =
        new Dictionary<string, IReadOnlyList<GeocodeCandidate>>(StringComparer.OrdinalIgnoreCase)
        {
            ["1 Fake St"] = [new GeocodeCandidate("1 Fake St, Fake City", ReferencePoint)],
        };

    /// <summary>Offsets a coordinate by roughly <paramref name="kmLat"/>/<paramref name="kmLng"/>
    /// kilometers — a rough approximation, sufficient for fake/test data only.</summary>
    private static GeoCoordinate Offset(GeoCoordinate origin, double kmLat, double kmLng)
    {
        const double kmPerDegreeLat = 111.0;
        var kmPerDegreeLng = 111.0 * Math.Cos(origin.Latitude * Math.PI / 180.0);

        return new GeoCoordinate(
            origin.Latitude + (kmLat / kmPerDegreeLat),
            origin.Longitude + (kmLng / kmPerDegreeLng));
    }
}
