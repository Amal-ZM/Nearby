using Nearby.Application.Abstractions;
using Nearby.Application.Exceptions;

namespace Nearby.TestSupport;

/// <summary>
/// In-memory <see cref="IGeocodingProvider"/> test double (plan.md §7, §14). Returns candidates
/// only for known queries (seeded from <see cref="FakeProviderSeedData"/> by default); any other
/// query resolves to an empty list, exercising the "address could not be resolved" path
/// (spec FR-021) without throwing. <see cref="SimulateOutage"/> exercises the separate
/// "service unavailable" path (spec FR-025).
/// </summary>
public class FakeGeocodingProvider : IGeocodingProvider
{
    private readonly Dictionary<string, IReadOnlyList<GeocodeCandidate>> _candidatesByQuery;

    public bool SimulateOutage { get; set; }

    public FakeGeocodingProvider(IReadOnlyDictionary<string, IReadOnlyList<GeocodeCandidate>>? seedCandidates = null)
    {
        _candidatesByQuery = new Dictionary<string, IReadOnlyList<GeocodeCandidate>>(
            seedCandidates ?? FakeProviderSeedData.DefaultGeocodeCandidates,
            StringComparer.OrdinalIgnoreCase);
    }

    public void AddQuery(string query, IReadOnlyList<GeocodeCandidate> candidates) =>
        _candidatesByQuery[query] = candidates;

    public Task<IReadOnlyList<GeocodeCandidate>> GeocodeAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (SimulateOutage)
        {
            throw new ServiceUnavailableAppException(
                "GEOCODING_PROVIDER_UNAVAILABLE",
                "The geocoding data source is temporarily unavailable.");
        }

        IReadOnlyList<GeocodeCandidate> candidates = _candidatesByQuery.TryGetValue(query, out var found)
            ? found
            : [];

        return Task.FromResult(candidates);
    }
}
