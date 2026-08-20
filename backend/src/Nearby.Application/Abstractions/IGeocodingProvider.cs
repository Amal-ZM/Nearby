namespace Nearby.Application.Abstractions;

/// <summary>
/// Port to an external geocoding data source (plan.md §7, constitution Principle XII). See
/// <see cref="IPlaceSearchProvider"/> for the shared design rationale.
///
/// Implementations MUST throw
/// <see cref="Nearby.Application.Exceptions.ServiceUnavailableAppException"/> when the provider
/// itself is unreachable/erroring (spec FR-025), and return an empty list — not throw — when the
/// address simply has no matches (spec FR-021 distinguishes "unresolvable address" from
/// "service unavailable").
/// </summary>
public interface IGeocodingProvider
{
    /// <summary>
    /// Resolves free-text <paramref name="query"/> to zero or more candidate coordinates
    /// (spec FR-006).
    /// </summary>
    Task<IReadOnlyList<GeocodeCandidate>> GeocodeAsync(
        string query,
        CancellationToken cancellationToken = default);
}
