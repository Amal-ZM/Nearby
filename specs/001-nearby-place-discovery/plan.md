# Implementation Plan: Nearby Place Discovery

**Branch**: `001-nearby-place-discovery` | **Date**: 2026-08-20 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-nearby-place-discovery/spec.md`, refined with
explicit technical-stack, architecture, and deliverable requirements from the product/tech owner.

## Summary

Nearby lets visitors search for supermarkets, pharmacies, nurseries, and schools near either
their current browser location or a searched address, filtered by category and a bounded radius,
with results ordered by distance and showing the place's average rating. Registered users can
additionally rate, review, and favorite places. Technical approach: an Angular (TypeScript) SPA
calling an ASP.NET Core (C#) Web API organized per Clean Architecture
(Domain/Application/Infrastructure/API), with SQL Server (via EF Core, using the `geography`
spatial type for distance queries) as the system of record for Users (ASP.NET Core Identity),
Places, Categories, Reviews, and Favorites; Redis caches externally sourced place/geocoding
results behind an `IPlaceSearchProvider`/`IGeocodingProvider` abstraction so the concrete
provider stays swappable and network-free in tests. Sections 1–17 below give the full
architecture; supporting detail lives in `research.md`, `data-model.md`, `contracts/openapi.yaml`,
and `quickstart.md`, cross-referenced throughout rather than duplicated.

## Technical Context

**Language/Version**: Backend: C# / .NET 8 LTS (resolved 2026-08-20 — the only SDK installed in
the development environment at Foundation implementation time; originally scoped as .NET 10, see
Decisions Requiring Developer Approval #2). Frontend: TypeScript 5.x / Angular 22 (latest stable
available at project setup, exceeds the minimum Angular 20 target).

**Primary Dependencies**:
- Backend: ASP.NET Core Web API, Entity Framework Core (SQL Server provider + NetTopologySuite
  for `geography`), ASP.NET Core Identity, JWT Bearer authentication, dependency injection via
  the built-in ASP.NET Core container, `Microsoft.Extensions.Caching.StackExchangeRedis`,
  structured JSON logging (`ILogger` with a JSON formatter, or Serilog — an implementation-time
  choice, not architecturally significant).
- Frontend: Angular Router, HttpClient, RxJS, Angular CDK (§13); no full component library
  dependency for v1.

**Storage**: SQL Server (Users/Identity, Places, Categories, Reviews, Favorites — §4) + Redis
(nearby-search and geocoding result cache only — §10; never the primary/persistent database).

**Testing**: Backend: xUnit unit tests (Application layer, mocked ports) + xUnit integration
tests (Infrastructure/API, Testcontainers-hosted SQL Server + Redis, fake external provider).
Frontend: Vitest with jsdom (resolved 2026-08-20 — the actual Angular CLI 22 default at
Foundation implementation time; originally scoped as Jasmine/Karma, which Angular has since
replaced as its default `ng test` runner). Full strategy in §14.

**Target Platform**: Web — server-hosted ASP.NET Core Web API + Angular SPA, used from modern
desktop and mobile browsers.

**Project Type**: web (frontend + backend)

**Performance Goals**: Nearby-search results returned within 3 seconds end-to-end under normal
conditions (spec SC-002); API-level budget of ≤1.5s p95 on a cache miss (live provider round
trip) and ≤200ms p95 on a cache hit. Detail in §16.

**Constraints**: Clean Architecture layering with inward-only dependencies; all external
place/geocoding access through the two abstraction ports in §7; Redis restricted to a fail-open
cache role, never primary storage (§10); radius limited to the spec's preset set {1, 3, 5, 10,
25} km; results capped at 20 per search; no per-user search-location retention; no secrets in
source control.

**Scale/Scope**: Single Angular SPA + single ASP.NET Core Web API (no microservices) for this
initial release; 5 persisted entities (Identity User, Category, Place, Review, Favorite); ~14 API
operations (`contracts/openapi.yaml`); 4 seeded categories, extensible.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design.*

| # | Principle | Assessment |
|---|---|---|
| I | Specification-First (Spec Kit) | PASS — this plan follows an approved, clarified spec.md; no stage skipped. |
| II | Spec precedes implementation | PASS — no code produced by this command; plan only. |
| III | Separation of requirements/architecture/impl/verification | PASS — this plan.md is the architecture layer only; data-model/contracts/quickstart support it without prescribing task-level implementation. |
| IV | Clean Architecture (backend) | PASS — §1–§2 define Domain/Application/Infrastructure/Api with inward-only dependencies. |
| V | SOLID & dependency inversion | PASS — provider ports (§7) and repository interfaces are the DI seams; Infrastructure implements, Application/Domain depend only on interfaces. |
| VI | Secure authentication & authorization | PASS — §6; every contract endpoint has an explicit auth requirement. |
| VII | Input validation & web vulnerability protection | PASS — §11, §15; validation at the API boundary, parameterized EF Core queries only. |
| VIII | Testability & automated testing | PASS — §14 layered test strategy matches the unit/integration/contract split this principle requires. |
| IX | AI-assisted development, mandatory human review | PASS — this AI-drafted plan requires human review/approval (see Decisions Requiring Developer Approval) before `/speckit-tasks`/`/speckit-implement` proceed. |
| X | Observability, structured logging, correlation IDs | PASS — §12. |
| XI | Appropriate Redis caching | PASS — §10: TTL'd, namespaced, fail-open, never a system of record. |
| XII | Provider-independent location/place abstractions | PASS — §7; no vendor SDK types cross into Domain/Application. |
| XIII | Database integrity & EF Core practices | PASS — §4 defines required fields, FKs, and unique/spatial indexes. |
| XIV | Maintainable Angular architecture & reusable components | PASS — §13. |
| XV | Performance & scalability | PASS — §9, §16: geospatial indexing and capped result sets avoid full-table scans and unbounded responses. |
| XVI | Consistent API error handling | PASS — §11: single `problem+json` + `errorCode` + `correlationId` shape, no per-endpoint exceptions. |
| XVII | No secrets in source control | PASS — §15; provider API keys/connection strings are a deployment-configuration concern, not committed here. |

No violations identified. **Complexity Tracking is empty** — no deviations require justification.

---

## 1. Architecture

Clean Architecture with four backend projects and strict inward-only dependencies:

```text
Nearby.Api  →  Nearby.Application  →  Nearby.Domain
                      ↑
             Nearby.Infrastructure
```

- **Domain**: Entities (User's domain-relevant identity, Category, Place, Review, Favorite),
  value objects (e.g., a `Rating` value object enforcing 1–5), and domain rules. No framework or
  package references beyond the base class library.
- **Application**: Use cases (Register, Login, RefreshToken, SearchNearby, GetPlaceDetails,
  SubmitReview, DeleteReview, AddFavorite, RemoveFavorite, ListFavorites), the
  `IPlaceSearchProvider`/`IGeocodingProvider`/repository interfaces it depends on, and DTOs.
  Contains no EF Core, Redis, or HTTP types.
- **Infrastructure**: EF Core `DbContext` and repository implementations, ASP.NET Core Identity
  configuration, the Redis cache wrapper, and the concrete place/geocoding provider adapter(s).
  Implements every interface Application defines.
- **Api**: Controllers/endpoints, request/response DTO mapping, the correlation-ID and global
  exception-handling middleware, JWT authentication/authorization wiring, and the composition
  root (DI container registration) that wires Infrastructure implementations to Application
  interfaces.

Request flow: `Api` receives an HTTP request → resolves an Application use case via DI → the use
case calls Domain rules and Infrastructure-implemented interfaces → Infrastructure talks to SQL
Server / Redis / the external provider → the use case returns a result/DTO → `Api` maps it to the
HTTP response (or to the standard error shape, §11).

Frontend architecture (Angular) is covered separately in §13; it communicates with the backend
exclusively through the contract in `contracts/openapi.yaml`.

## 2. Project Structure

### Documentation (this feature)

```text
specs/001-nearby-place-discovery/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md         # Phase 1 output
├── quickstart.md         # Phase 1 output
├── contracts/
│   └── openapi.yaml      # Phase 1 output
└── tasks.md              # Phase 2 output (/speckit-tasks — not created by /speckit-plan)
```

### Source Code (repository root)

```text
backend/
├── src/
│   ├── Nearby.Domain/            # Entities, value objects, domain rules — no framework deps
│   ├── Nearby.Application/       # Use cases, IPlaceSearchProvider/IGeocodingProvider and
│   │                             #   repository interfaces, DTOs
│   ├── Nearby.Infrastructure/    # EF Core (SQL Server + spatial), Identity, Redis cache,
│   │                             #   concrete place/geocoding provider adapter(s)
│   └── Nearby.Api/               # Controllers/endpoints, correlation-id and global
│                                 #   exception-handling middleware, JWT auth wiring, DI root
└── tests/
    ├── Nearby.Domain.Tests/
    ├── Nearby.Application.Tests/     # Unit tests, mocked ports
    ├── Nearby.Infrastructure.Tests/  # Testcontainers-backed integration tests
    └── Nearby.Api.Tests/             # WebApplicationFactory contract/integration tests

frontend/
├── src/
│   ├── app/
│   │   ├── core/                # Auth (token storage/refresh), HTTP interceptors (auth,
│   │   │                        #   correlation id, error mapping), route guards
│   │   ├── shared/               # place-card, category-filter, radius-select, rating-stars,
│   │   │                        #   empty-state, error-page components
│   │   ├── features/
│   │   │   ├── auth/             # register, login
│   │   │   ├── search/           # location input, category/radius selection, results list
│   │   │   ├── place-details/    # details view, rating/review submission
│   │   │   └── favorites/        # favorites list
│   │   └── app.routes.ts
│   └── ... (Angular CLI standard layout)
└── (component/service *.spec.ts files co-located per Angular convention)
```

**Structure Decision**: Web application with separate `backend/` and `frontend/` roots. The
backend is split into four projects specifically so the Clean Architecture dependency direction
in §1 is enforced by the C# compiler (each project can only reference the layers inward of it),
not just by convention or code review.

## 3. Domain Model

Full field-level detail is in `data-model.md`; summary:

- **User** — Identity-backed account holder. Owns Reviews and Favorites. No search-location
  history is stored against it.
- **Category** — Extensible classification (`supermarket`, `pharmacy`, `nursery`, `school`
  seeded; new keys addable without schema change).
- **Place** — A real-world location, sourced from an external provider and persisted locally on
  first encounter, keyed by `(ProviderName, ProviderPlaceId)` to prevent duplicates. Carries a
  denormalized `AverageRating`/`ReviewCount` derived from its Reviews.
- **Review** — One user's rating (1–5, required) plus optional text for one Place. At most one
  per `(User, Place)`; a repeat submission updates the existing row.
- **Favorite** — A `(User, Place)` saved-association marker; at most one per pair.

Authorization rules (only the owning user may modify their own Review/Favorite) are enforced in
the Application layer on every write use case, not only via UI affordances — see §6 and §15.

## 4. Database Design

SQL Server, accessed only through EF Core (no raw SQL, no direct connections from Application or
Domain). Key design points (full detail in `data-model.md`):

- **Integrity**: Foreign keys from Review/Favorite → User and → Place; required-field
  constraints matching FR-level validation (e.g., `Review.Rating` constrained 1–5 at the
  database level via a check constraint, not only in application code, to survive any future
  direct-DB access path).
- **Uniqueness**: Unique index on `Place (ProviderName, ProviderPlaceId)`; unique index on
  `Review (UserId, PlaceId)`; unique index on `Favorite (UserId, PlaceId)`.
- **Geospatial**: `Place.Location` stored as a `geography` column (point) with a spatial index,
  enabling `STDistance`-based radius filtering and ordering without full-table scans.
- **Extensibility**: Category is a data table, not an enum/constant list, so new place types can
  be added without a schema migration touching existing rows (spec FR-028). `Place` carries a
  `ProviderName` column from day one, anticipating multiple concurrent providers later without a
  later migration to add it.
- **Migrations**: All schema changes MUST ship as EF Core migrations checked into source control;
  no manual/undocumented schema edits (constitution Principle XIII). Destructive migrations must
  be called out explicitly when they occur (none are introduced by this initial design).

## 5. API Boundaries

Full contract in `contracts/openapi.yaml`. Resource groups and their responsibility boundaries:

- **Auth** (`/auth/register`, `/auth/login`, `/auth/refresh`, `/auth/logout`) — owns account
  creation and session issuance; the only endpoints that accept credentials.
- **Categories** (`/categories`) — read-only, public, backs category selection.
- **Places** (`/places/nearby`, `/places/geocode`, `/places/{id}`) — public reads; owns location
  resolution and nearby search (§8) and place-detail composition.
- **Reviews** (`/places/{id}/reviews`) — authenticated writes only; every operation acts on "the
  caller's own review for this place" — there is no endpoint shape that can target another
  user's review (structural enforcement of FR-018, not just a runtime check).
- **Favorites** (`/places/{id}/favorite`, `/favorites`) — authenticated; same
  caller-scoped-only design as Reviews.

Controllers/endpoints in `Nearby.Api` contain no business logic — each maps a request to exactly
one Application use case call and maps the result (or a thrown domain/validation exception,
via the global exception handler, §11) to an HTTP response. This keeps the API boundary a thin
translation layer, consistent with Clean Architecture (§1).

## 6. Authentication Design

- **Identity provider**: ASP.NET Core Identity manages user accounts, password hashing, and
  lockout policy — no custom credential storage (constitution Principle VI).
  Registration enforces the password rule from the spec: ≥8 characters, at least one uppercase
  letter, one lowercase letter, and one digit.
- **Tokens**: Short-lived JWT access tokens (15 minutes) signed with a server-held key, carrying
  the user id and any authorization claims needed (none beyond "authenticated" for v1 — no
  admin/role distinction in scope). A longer-lived (7-day), rotating, server-side-hashed opaque
  refresh token is issued alongside it; each use rotates it, and reuse of an already-rotated
  refresh token invalidates the whole chain (replay detection).
- **Authorization policy**: every endpoint declares its requirement explicitly — public
  (`security: []` in the contract) for browsing/search/details/categories, `bearerAuth` for
  everything under Reviews/Favorites and `/auth/logout`. No endpoint is implicitly public by
  omission.
- **Client flow**: the Angular `core` auth interceptor attaches the access token to outgoing
  requests, and on a 401 caused by expiry, calls `/auth/refresh` once and retries the original
  request; a second 401 clears the session and routes to login (implements spec FR-004 without
  forcing credential re-entry on every short-lived token expiry, per FR-003).

## 7. Location/Provider Abstraction

Two Application-owned interfaces, implemented only in Infrastructure:

- **`IGeocodingProvider`**: free-text address/place name → one or more candidate coordinates.
- **`IPlaceSearchProvider`**: coordinates + category + radius → candidate places (name, address,
  coordinates, provider place id).

Domain and Application code depend only on these interfaces — no vendor SDK types, request
shapes, or API keys appear above the Infrastructure layer (constitution Principle XII). The
concrete external provider (a commercial geocoding/places API) is selected during Infrastructure
implementation and is a **decision requiring developer approval** (see below) — the architecture
does not depend on which one is chosen. All Application-layer and API contract tests run against
a fake implementation of both interfaces (§14), so no test requires network access or provider
credentials.

## 8. Nearby Search Strategy

1. Resolve the search center: either the browser-supplied coordinates directly, or a coordinate
   chosen by the user from `IGeocodingProvider` candidates (address search).
2. Call `IPlaceSearchProvider` (wrapped in the Redis cache described in §10) for the given
   category/coordinates/radius.
3. **Upsert** each returned place into the local `Place` table, matched by
   `(ProviderName, ProviderPlaceId)` — insert if new, update mutable fields (name/address) if
   already known. This is what allows Reviews/Favorites (locally owned data) to attach to
   externally sourced places.
4. Query the now-current set of local `Place` rows for this search (their `Location` column) with
   a `STDistance`-bounded, radius-filtered, distance-ordered query, joined to each place's
   denormalized `AverageRating`/`ReviewCount`.
5. Return the nearest 20 (spec FR-011a), never more, never paginated in this version.

The **external provider is authoritative for place existence/location/category**; the **local
database is authoritative for ratings, reviews, and favorites** — a search always merges both.
This two-source design, not just the caching layer, is why placing an upsert step between
"call provider" and "query for results" is necessary rather than optional.

## 9. Distance Calculation Strategy

Distance is always computed from geographic coordinates using SQL Server's
`geography.STDistance()` against the spatial-indexed `Place.Location` column — never by comparing
address strings (spec FR-010), and never trusting a provider-reported distance figure as
authoritative for radius filtering, since the provider's notion of "distance" (e.g., driving
distance) may not match Nearby's straight-line radius contract. Distance is recomputed
server-side after the upsert step (§8) so radius filtering and nearest-to-farthest ordering are
always consistent with what is actually stored, and cheap to test (a known coordinate pair has a
deterministic expected distance, unlike a black-box provider figure).

## 10. Redis Caching Strategy

Redis caches only `IPlaceSearchProvider`/`IGeocodingProvider` results — never Users, Reviews,
Favorites, or any authoritative data (constitution Principle XI: Redis is never the primary
database).

- **Keys**: namespaced, e.g., `nearby:search:{category}:{lat_rounded}:{lng_rounded}:{radiusKm}`
  and `nearby:geocode:{normalized_address}`. Coordinates are rounded to increase hit rate for
  nearby repeat searches.
- **TTL**: 10 minutes for search results; 24 hours for geocoding results (addresses resolve to a
  stable point far more slowly than place listings change).
- **Fail-open**: every cache read/write is wrapped so a Redis error or unavailability falls back
  to a live provider call, logs the failure (§12), and never surfaces as a user-facing error. The
  application must remain fully correct — only slower — with Redis absent entirely.
- **Privacy**: cache keys are derived from location, not from the requesting user, so no
  per-user search history is created as a caching side effect (spec FR-029).

## 11. Error Handling

- **Global exception-handling middleware** in `Nearby.Api`, first meaningful stage after the
  correlation-ID middleware (§12), catches every unhandled exception and any thrown
  domain/validation exception, and translates it into a single response shape: RFC 9457
  `application/problem+json`, extended with a stable machine-readable `errorCode` and the
  request's `correlationId`. No stack trace, exception message internals, or infrastructure
  detail is ever included in the response body (spec FR-022; constitution Principle XVI).
- **Status code mapping**: validation failures → 400; unauthenticated → 401; authorization
  failures (acting on another user's data) → 403/404 (structurally prevented per §5, but mapped
  defensively); not-found → 404; external provider unavailable/slow → 502/503 with a
  user-friendly `detail` message (spec FR-025); everything else unexpected → 500 with a generic
  message.
- **Frontend**: a single Angular HTTP error interceptor recognizes the standard error shape and
  routes it to either inline form/field errors (400s) or the shared friendly error-page component
  (500s/502s/503s), always surfacing the `correlationId` for support reference (spec SC-006).

## 12. Logging and Observability

- **Correlation IDs**: a first-in-pipeline middleware reads an inbound `X-Correlation-Id` header
  or generates a new GUID, attaches it to the `ILogger` scope for the request, includes it in
  every log entry for that request, and returns it on the response (including error responses,
  §11) via the same header (spec FR-024).
- **Structured logging**: all backend logs are structured (JSON-shaped fields, not interpolated
  free text), enabling correlation-ID-based cross-log search. Secrets, full credentials, and raw
  JWTs are never logged (constitution Principle X).
- **What gets logged**: request start/end with correlation id and status code; every external
  provider call (success/failure/latency); every cache hit/miss/failure; every unhandled
  exception with enough context to diagnose without reproducing.

## 13. Frontend Architecture

Angular, organized as `core` / `shared` / `features` (§2):

- **`core`**: singleton, app-wide concerns — the auth token store and silent-refresh logic (§6),
  HTTP interceptors (attach bearer token; attach/propagate correlation id; map error responses,
  §11), and route guards that gate the *rate/review/favorite actions* behind login without
  gating the *browsing pages themselves* (consistent with spec FR-019's public-browsing rule —
  guards protect actions/API calls, not page navigation).
- **`shared`**: presentational, reusable, independently unit-testable components used across
  features — `place-card`, `category-filter`, `radius-select`, `rating-stars`, `empty-state`,
  `error-page` — built with Angular CDK primitives for accessibility rather than a full design
  system dependency (constitution Principle XIV).
- **`features`**: one module/area per user-facing capability (`auth`, `search`, `place-details`,
  `favorites`), each depending on `shared`/`core` but not on each other's internals — components
  never call `HttpClient` directly, only injectable feature/data services do.
- **State**: search parameters and results are held in a feature-scoped service (not global
  app-wide state) since only the `search` feature needs them; auth state (current user, token
  validity) lives in a `core` service since multiple features depend on it.

## 14. Testing Strategy

- **Backend unit tests** (`Nearby.Application.Tests`, `Nearby.Domain.Tests`): xUnit; every use
  case tested against mocked `IPlaceSearchProvider`/`IGeocodingProvider`/repository interfaces —
  no network, no database, no Redis.
- **Backend integration tests** (`Nearby.Infrastructure.Tests`): xUnit against a real SQL Server
  and Redis instance via Testcontainers, verifying EF Core mappings, spatial queries (§9), unique
  constraints (§4), and the Redis cache wrapper's fail-open behavior (§10) — using the **fake**
  place/geocoding provider so no live third-party calls occur in CI.
- **API contract/integration tests** (`Nearby.Api.Tests`): xUnit + `WebApplicationFactory`,
  exercising each `contracts/openapi.yaml` endpoint end-to-end (success and key failure paths),
  including the error shape (§11) and correlation-id propagation (§12).
- **Frontend unit/component tests**: Vitest with jsdom (Angular CLI 22 default), covering
  `shared` component behavior in isolation and `core`/`features` services with
  `HttpTestingController`.
- **Manual/E2E validation**: `quickstart.md`'s 8 scenarios, run against the fake provider,
  validate the feature end-to-end before release.
- **Definition of done** (constitution Principle VIII): no task/use case is complete without its
  associated tests existing and passing — tests are not a follow-up task.

## 15. Security Considerations

- Passwords hashed exclusively via ASP.NET Core Identity — never custom hashing/storage.
- JWT access tokens short-lived; refresh tokens rotated and reuse-detected (§6).
- All external input (registration fields, address search text, radius, category, rating, review
  text) validated at the API boundary before use; radius/category are validated against the
  fixed preset/category list, not accepted as arbitrary values (spec FR-027).
- EF Core (LINQ) only — no raw/concatenated SQL, eliminating SQL injection by construction.
- Ownership checks (Reviews/Favorites can only be modified by their owner) are enforced in the
  Application layer against the authenticated user id from the JWT — never trusted from a
  client-supplied field (spec FR-018).
- HTTPS enforced; CORS restricted to the known frontend origin(s) — no wildcard origin.
- No sensitive exception detail (stack traces, connection strings, internal identifiers) ever
  reaches a client response (§11).
- Secrets (JWT signing key, SQL Server connection string, Redis connection string, external
  provider API key) are supplied via environment variables/user-secrets/a secrets manager —
  never committed to source control (constitution Principle XVII).
- **Gap flagged, not yet designed**: rate limiting / brute-force protection on `/auth/login` and
  `/auth/register` is not specified in the spec and is not included in this design — listed under
  Decisions Requiring Developer Approval below.

## 16. Performance Considerations

- Spatial index on `Place.Location` keeps radius/ordering queries sublinear as the place catalog
  grows, instead of a full-table scan per search (§4, §9).
- Result sets capped at 20 places per search — bounds both query and payload size regardless of
  local density (spec FR-011a).
- Redis caching (§10) removes the external provider round trip from the hot path on repeat
  searches in the same area, directly targeting the ≤200ms cache-hit budget in Technical Context.
- All I/O (EF Core, Redis, external provider HTTP calls) is asynchronous end-to-end to avoid
  thread-pool starvation under concurrent search load.
- Review/Favorite writes update the denormalized `Place.AverageRating`/`ReviewCount` in the same
  transaction as the write, avoiding an expensive aggregate query on every place-detail read.
- Not yet load-tested or capacity-planned for a specific concurrent-user target — flagged under
  Technical Risks below.

## 17. Development Phases / Dependencies

Phased for incremental delivery, aligned with the spec's user-story priorities (P1–P3) and the
constitution's foundational-before-feature ordering:

1. **Phase A — Foundational** (blocks everything below): solution/project scaffolding per §2;
   EF Core `DbContext` + Identity setup + initial migration (§4); correlation-id and global
   exception-handling middleware (§11, §12); JWT auth wiring (§6); the
   `IPlaceSearchProvider`/`IGeocodingProvider` interfaces plus their fake test implementation
   (§7); Redis cache wrapper (§10, wired but not yet used).
2. **Phase B — Discovery core** (spec User Stories 2 & 3, P1): nearby-search and geocoding use
   cases, the upsert-on-search flow (§8), category listing, and the corresponding Angular
   `search` feature. Depends on Phase A.
3. **Phase C — Auth-facing (spec User Story 1, P1)**: registration/login/refresh UI and API,
   independently deliverable in parallel with Phase B since it depends only on Phase A.
4. **Phase D — Place details (spec User Story 4, P2)**: place-detail use case/endpoint and
   Angular `place-details` feature. Depends on Phase B (needs places to exist locally) — can
   start once Phase B's upsert flow works.
5. **Phase E — Reviews & Favorites (spec User Stories 5 & 6, P2/P3)**: depends on Phase C (auth)
   and Phase D (a place-details surface to act from).
6. **Phase F — Resilience & empty/error states (spec User Story 7, P2)**: cuts across B–E;
   scheduled after each contributing feature has a happy path, since it hardens behavior those
   features already exhibit (provider outage handling, empty states, friendly error pages).
7. **Phase G — Hardening**: security review against §15, performance validation against §16,
   full `quickstart.md` run-through.

This phase breakdown is directional input for `/speckit-tasks`, not the task list itself.

---

## Technical Risks

1. **Category-coverage risk for "Nursery"**: commercial place-provider category taxonomies
   commonly cover supermarkets, pharmacies, and schools cleanly, but "nursery"/early-childcare is
   inconsistently categorized (or split across "kindergarten," "child care," "preschool") across
   providers. The chosen provider may under-return results for this one category. Mitigation is
   provider-dependent and can't be finalized until the provider is selected (see approvals list).
2. **External provider cost/throughput at scale**: nearby search is a high-frequency, per-user
   action. Even with Redis caching (§10), low-density areas or a spike in distinct locations
   searched will generate frequent cache misses and live provider calls, with direct cost and
   rate-limit exposure that hasn't been budgeted or load-tested.
3. **Local `Place` data staleness**: the upsert-on-search strategy (§8) only refreshes a place's
   local record when someone happens to search near it again. A place that closes, moves, or
   renames will show stale data indefinitely if no one searches that area again — there is no
   background reconciliation job in this design.
4. **Spatial query performance at scale is unvalidated**: the `geography`/spatial-index design
   (§4, §9) is architecturally sound but has not been load-tested against a realistic place-count
   and concurrent-search volume; index tuning needs may only surface under real data.
5. **Refresh-token client complexity**: silent token refresh (§6) is a common source of subtle
   bugs — e.g., multiple concurrent requests hitting 401 simultaneously and each independently
   triggering a refresh call/race. Needs careful single-flight handling in the Angular interceptor.
6. **No rate limiting on authentication endpoints**: `/auth/login` and `/auth/register` have no
   brute-force/credential-stuffing mitigation in this design (the spec is silent on it); this is
   a security gap for a first production release, not just a nice-to-have.
7. **Redis fail-open path is load-bearing but untested by default**: if Redis becomes unavailable,
   every search silently falls back to the (slower, rate-limited, costed) live provider — meaning
   a Redis outage and a provider cost/latency spike happen simultaneously. The fallback must be
   integration-tested (§14), not just implemented, or this risk is invisible until it happens in
   production.

## Decisions Requiring Developer Approval

1. **Concrete external geocoding/place provider selection** (§7, Risk 1 & 2) — a business/cost
   decision (licensing, per-call pricing, rate limits, category-coverage fit for "nursery")
   that this plan deliberately does not make, since the architecture is provider-independent by
   design.
2. ~~**.NET 10 / Angular 20+ version pins**~~ — **Resolved 2026-08-20**: developer approved
   targeting **.NET 8 LTS** (the SDK actually installed) instead of .NET 10, and **Angular 22**
   (latest available, exceeds the Angular 20 minimum). Revisit .NET target if/when .NET 10 SDK
   is installed and the team wants to upgrade. As a consequence, the frontend unit-test runner is
   **Vitest** (Angular 22's `ng test` default), not Jasmine/Karma as originally scoped in §14 —
   no separate approval needed, this follows directly from the Angular 22 decision.
3. **JWT access/refresh token lifetimes** (15 min / 7 days, §6) — confirm these satisfy any
   existing organizational security policy; adjust if not.
4. **Whether to include auth-endpoint rate limiting in this initial release** (Risk 6) — the spec
   doesn't request it and this plan doesn't budget time for it in Phase A/C; needs an explicit
   yes/no and, if yes, a phase to own it.
5. **Hosting/deployment target** — not specified anywhere in the spec or this plan, but it
   determines CORS origin configuration, HTTPS termination, and which secrets-manager mechanism
   satisfies constitution Principle XVII; needed before Phase A can be considered complete.
6. **Whether a background place-data refresh job is in scope** (Risk 3) — approving this adds a
   new component (a scheduled reconciliation job) not currently in §1's architecture; if not
   approved, staleness is an accepted MVP limitation.

## Post-Design Constitution Check

*Re-checked after Phase 1 (data-model.md, contracts/openapi.yaml, quickstart.md) and after
expanding this plan to the full §1–§17 design.*

No new violations were introduced by the detailed design:

- Data model keeps all cross-user protections and uniqueness rules as database-level unique
  indexes and check constraints, not just application logic — reinforces Principle XIII.
- Every `contracts/openapi.yaml` mutating endpoint declares its auth requirement explicitly,
  satisfying Principle VI's "every endpoint has an explicit authorization policy, including
  anonymous ones" requirement.
- Every error response across the contract uses the single `Error` schema, satisfying
  Principle XVI with no per-endpoint exceptions.
- The six items under Decisions Requiring Developer Approval are flagged explicitly rather than
  silently decided, consistent with Principle IX's human-accountability requirement for
  AI-assisted artifacts.

**Complexity Tracking remains empty** — no principle was bent or bypassed; open items are
unmade decisions, not violations.
