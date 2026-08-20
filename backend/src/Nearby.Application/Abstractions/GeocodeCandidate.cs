namespace Nearby.Application.Abstractions;

/// <summary>
/// One candidate resolution of a free-text address/place-name query (spec FR-006), as returned
/// by <see cref="IGeocodingProvider"/>.
/// </summary>
/// <param name="Label">A human-readable label the caller can use to disambiguate between
/// multiple candidates.</param>
/// <param name="Coordinate">The candidate's geographic location.</param>
public record GeocodeCandidate(string Label, GeoCoordinate Coordinate);
