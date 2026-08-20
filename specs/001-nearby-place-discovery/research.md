# Phase 0 Research: Nearby Place Discovery

**Input**: `spec.md` (specs/001-nearby-place-discovery), Nearby Constitution v1.0.0

Each item below resolves one open technical unknown from the plan's Technical Context. Format:
Decision / Rationale / Alternatives considered.

## 1. External location/place data provider

**Decision**: Access an external location/place provider exclusively through two
application-defined ports — `IGeocodingProvider` (address/text → coordinates) and
`IPlaceSearchProvider` (coordinates + category + radius → candidate places) — per constitution
Principle XII. The initial concrete Infrastructure adapter targets a single commercial
provider with (a) text geocoding and (b) category/type-filterable nearby search covering
supermarkets, pharmacies, schools, and childcare/nursery-equivalent venues, selected during
Infrastructure implementation — not fixed here, since the abstraction is what the architecture
depends on, not the vendor.

**Rationale**: The constitution requires provider independence and testability without network
access; a fake/stub implementation of both ports is used for all Application-layer and contract
tests. Deferring the specific vendor to Infrastructure implementation (behind the port) means a
provider swap is a config + one adapter class change, not a plan or Application-layer change.

**Alternatives considered**: Hard-coding a specific provider's SDK types into Application/Domain
— rejected, violates Principle XII and constitution's technology-stack governance (vendor lock-in
without an amendment). Building an in-house place database from scratch — rejected as out of
scope; user story and FR-029 assume an external source of place data with the application adding
its own ratings/reviews/favorites layer on top.

## 2. Local persistence of externally sourced places

**Decision**: The first time a place returned by `IPlaceSearchProvider` is encountered for a
given provider place identifier, it is upserted into the local `Place` table (name, category,
address, coordinates, provider reference id). All subsequent Reviews and Favorites reference this
local `Place.Id`, never the provider's identifier directly.

**Rationale**: Reviews and Favorites are relational data owned by Nearby (FR-014–FR-018) and must
have a stable local foreign key; the external provider is not a system of record the app
controls (Assumption in spec.md). Keying local rows by `(ProviderName, ProviderPlaceId)` with a
unique constraint prevents duplicate Place rows for the same real-world place.

**Alternatives considered**: Storing reviews/favorites keyed directly by provider place ID with
no local Place row — rejected, complicates FK integrity (constitution XIII) and duplicate/rating
aggregation logic, and breaks if a provider ID format or provider itself changes.

## 3. Redis caching strategy for nearby search

**Decision**: Cache `IPlaceSearchProvider` and `IGeocodingProvider` results in Redis, keyed by a
namespaced, rounded cache key such as `nearby:search:{category}:{lat_rounded}:{lng_rounded}:{radiusKm}`
and `nearby:geocode:{normalized_address}`. Search results TTL: 10 minutes. Geocoding results TTL:
24 hours (addresses resolve to the same point far more slowly than place data changes). Cache
reads/writes are wrapped so any Redis failure falls back to a live provider call and is logged,
never surfaced as a user-facing error, per constitution Principle XI.

**Rationale**: Satisfies FR-026 (appropriate caching without staleness beyond a reasonable
window) and FR-029 (no per-user search-location retention — cache keys are location-derived, not
user-derived, so no personal search history is created). Coordinate rounding (e.g., to ~1km grid)
increases cache hit rate for nearby repeat searches without materially harming result accuracy at
the 1–25 km radius scale in FR-008.

**Alternatives considered**: Caching per-user — rejected, directly conflicts with FR-029.
Unbounded/no-TTL caching — rejected, violates Principle XI's explicit-expiration requirement and
risks serving stale place data indefinitely.

## 4. Distance calculation & geospatial indexing

**Decision**: Store place coordinates as a SQL Server `geography` column (via the EF Core spatial
extension / NetTopologySuite) with a spatial index, and compute distance using
`geography.STDistance()` for both radius filtering (FR-009) and nearest-to-farthest ordering
(FR-011), never by comparing address strings (FR-010).

**Rationale**: Directly satisfies FR-010 and constitution Principles XIII (indexes on geospatial
columns) and XV (geospatial indexing over full-table scans). SQL Server's native spatial type and
index make radius queries and distance-based ordering efficient without pulling the full place
table into application memory.

**Alternatives considered**: Storing raw lat/lng floats and computing Haversine distance in
application code — rejected as the primary approach because it cannot use a spatial index and
forces a full scan per search; may still be used incidentally for provider-response deduplication
before persistence, not for query-time filtering/ordering.

## 5. Backend automated testing approach

**Decision**: xUnit for all backend test projects. Application-layer unit tests use a mocking
library (e.g., NSubstitute) against the `IGeocodingProvider`/`IPlaceSearchProvider`/repository
interfaces — no network, no database. Infrastructure integration tests run against a real SQL
Server and Redis instance started via Testcontainers, plus a fake place/geocoding provider
implementation (per constitution Principle XII) so no live third-party calls occur in CI. API
contract/integration tests use `WebApplicationFactory` against the same Testcontainers-backed
dependencies.

**Rationale**: Matches constitution Principle VIII's layered testing requirement precisely
(Application unit tests isolated from infrastructure; Infrastructure and API tests verify real
EF Core/Redis behavior) while keeping CI runs deterministic and free of external network calls,
consistent with Principle XII's testability requirement.

**Alternatives considered**: EF Core InMemory provider for all data tests — rejected as the sole
approach because it does not exercise the SQL Server `geography` spatial queries central to
FR-009/FR-011, which is exactly the logic most in need of integration coverage.

## 6. Frontend UI component approach

**Decision**: Use Angular's standalone components with a small internal shared component library
(`shared/` — e.g., `place-card`, `category-filter`, `radius-select`, `rating-stars`,
`empty-state`) styled with plain SCSS and Angular CDK primitives (overlay, a11y) rather than a
full third-party design-system dependency.

**Rationale**: Satisfies constitution Principle XIV (reusable, independently testable shared
components) while keeping the dependency surface minimal for an initial release; Angular CDK
(not a full Material theme commitment) provides accessibility primitives (focus trapping,
overlays) without locking the visual design to a specific component library this early.

**Alternatives considered**: Angular Material (full library) — viable and not excluded for
later adoption, but deferred: committing to its theming system is a larger, harder-to-reverse
decision than the spec currently requires. Deferred, not rejected outright.

## 7. JWT authentication: token lifetime & refresh strategy

**Decision**: Short-lived JWT access tokens (15 minutes) issued by ASP.NET Core Identity's token
infrastructure, paired with a longer-lived, rotating opaque refresh token (7 days) stored
server-side (hashed) and tied to the user. The Angular client silently exchanges a refresh token
for a new access token when a request fails authorization due to expiry; refresh tokens are
invalidated (rotated) on each use and on logout.

**Rationale**: Satisfies constitution Principle VI's requirement for bounded token lifetimes with
a defined refresh strategy, and directly implements spec FR-004 (re-authentication required after
session expiry) without forcing the user to re-enter credentials on every short access-token
expiry, matching FR-003's "no re-entry of credentials per request" requirement.

**Alternatives considered**: Long-lived single JWT with no refresh — rejected, violates
Principle VI's bounded-lifetime requirement and increases the damage window of a leaked token.

## 8. Correlation ID propagation

**Decision**: A single ASP.NET Core middleware, first in the pipeline, reads an inbound
`X-Correlation-Id` header if present or generates a new GUID, stores it in
`HttpContext.Items` and an `ILogger` scope for the request, includes it in every structured log
entry for that request, and returns it on the `X-Correlation-Id` response header — including on
error responses (FR-024). The Angular `HttpClient` error interceptor extracts and surfaces it in
user-visible error messages/pages.

**Rationale**: Directly satisfies FR-024 and constitution Principle X, and gives SC-006
("support-referenceable identifier" on every error) a concrete, testable mechanism.

**Alternatives considered**: Relying solely on ASP.NET Core's built-in `HttpContext.TraceIdentifier`
— rejected as the sole mechanism because it is not guaranteed stable across a client-initiated
retry/redirect and isn't automatically client-supplied/echoed, whereas an explicit header is.

## 9. Standard API error response shape

**Decision**: All API errors use RFC 9457 `application/problem+json` as the base shape, extended
with two custom members: `errorCode` (stable, machine-readable, e.g., `RADIUS_OUT_OF_RANGE`) and
`correlationId`. A single exception-handling middleware maps domain/validation exceptions and
unhandled exceptions to this shape and an appropriate HTTP status code, never leaking exception
details (FR-022, FR-023).

**Rationale**: `problem+json` is a standard, framework-supported (`ProblemDetails` in ASP.NET
Core) shape, minimizing custom serialization code while still satisfying the "single consistent
structure across all endpoints" requirement of FR-023 and constitution Principle XVI.

**Alternatives considered**: A fully bespoke error envelope — rejected; reinvents what
`ProblemDetails` already provides with framework-level middleware support, for no added benefit.
