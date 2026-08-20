# Quickstart: Validating Nearby Place Discovery

This is a validation guide, not a build guide — it proves the feature works end-to-end against
the contracts in `contracts/openapi.yaml` and the data model in `data-model.md`. Implementation
steps (scaffolding projects, writing migrations, etc.) belong to `tasks.md`.

## Prerequisites

- Backend and frontend implemented per `plan.md` Project Structure, running locally.
- SQL Server and Redis instances reachable by the backend (local containers are sufficient).
- A configured place/geocoding provider adapter (research.md #1) — for local validation without
  external network access, the fake/stub provider (constitution Principle XII, research.md #5)
  may be used, pre-seeded with at least one place per category (Supermarket, Pharmacy, Nursery,
  School) at known coordinates.
- Backend reachable at `http://localhost:<api-port>/api`; frontend at `http://localhost:<app-port>`.

## Scenario 1 — Guest discovery by current location (User Story 2)

1. Open the app without logging in.
2. Grant/simulate browser location permission at the fake provider's seeded coordinates.
3. Select category "Supermarket" and radius "5 km".
4. **Expect**: `GET /api/places/nearby?...&category=supermarket&radiusKm=5` returns 200 with an
   array of at most 20 places, all within 5 km, ordered nearest-to-farthest (FR-009, FR-010,
   FR-011, FR-011a), each showing a rating or "not yet rated" (FR-012).
5. **Expect**: no login prompt appears — browsing is unauthenticated (FR-019).

## Scenario 2 — Guest discovery by address search (User Story 3)

1. Enter an address that resolves to a single known point.
2. **Expect**: `GET /api/places/geocode?query=...` returns one or more candidates; selecting one
   and re-running the search behaves identically to Scenario 1, centered on that point (FR-006).
3. Repeat with an address the provider cannot resolve.
4. **Expect**: a clear, non-technical message is shown, distinct from the "no results" empty
   state (FR-021), with an offer to switch to current-location search.

## Scenario 3 — Empty result state (User Story 7)

1. Search a category/radius/location combination the seeded fake provider has no matches for.
2. **Expect**: 200 response with an empty array, rendered as a friendly empty state with a
   suggestion (e.g., broaden radius), never a blank or error-looking screen (FR-020, SC-005).

## Scenario 4 — Register, log in, rate and review (User Story 1 + 5)

1. Register a new account with a password meeting FR-001a (≥8 chars, upper+lower+digit); confirm
   a weak password (e.g., `abc123`) is rejected with a clear message.
2. Log in; confirm subsequent authenticated requests succeed without resending credentials
   (FR-003) using the returned access token.
3. Open a place from Scenario 1's results and submit a rating of 5 with review text.
4. **Expect**: `POST /api/places/{id}/reviews` returns 200; re-fetching the place shows the new
   review and an updated `averageRating`/`reviewCount` (FR-014, FR-015).
5. Submit a rating of `7` (out of range).
6. **Expect**: 400 with `errorCode` set and no review persisted (FR-014, FR-027).
7. Submit a new rating/review for the same place from step 3.
8. **Expect**: the existing review is updated, not duplicated — one review per (user, place)
   (FR-015a).
9. Log out (or let the access token expire) and repeat step 3.
10. **Expect**: 401, with the client prompting login rather than silently failing (FR-004,
    FR-019).

## Scenario 5 — Favorites (User Story 6)

1. As the authenticated user from Scenario 4, favorite the place from Scenario 4 step 3.
2. **Expect**: `GET /api/favorites` includes it.
3. Favorite the same place again.
4. **Expect**: still exactly one entry — no duplicate (FR-017).
5. Remove it from favorites.
6. **Expect**: it no longer appears in `GET /api/favorites`.

## Scenario 6 — Cross-user protection (User Story 5, edge case)

1. As a second authenticated user, attempt to submit a review payload targeting the first user's
   review (e.g., by attempting to reference their review id or otherwise act as them).
2. **Expect**: the API only ever creates/updates/deletes the caller's own review for the given
   `placeId` — there is no operation that accepts another user's review/favorite id, so no such
   modification is possible (FR-018, SC-008).

## Scenario 7 — Correlation IDs and error shape (User Story 7)

1. Trigger any error response (e.g., Scenario 4 step 6).
2. **Expect**: response body matches `#/components/schemas/Error` in `contracts/openapi.yaml`
   (RFC 9457 `application/problem+json` plus `errorCode` and `correlationId`), and the same
   `correlationId` appears in the backend's structured logs for that request (FR-022, FR-023,
   FR-024, SC-006).

## Scenario 8 — External provider outage (edge case, FR-025, SC-010)

1. Perform a search (Scenario 1) so its result is cached (research.md #3).
2. Configure the fake/stub provider to simulate an outage (error on every call).
3. Repeat the identical search within the 10-minute cache TTL.
4. **Expect**: cached results are still returned successfully.
5. Perform a *different*, never-searched location with the provider still simulating an outage.
6. **Expect**: a friendly "temporarily unavailable" message (FR-025), not a raw 500 or crash.

## Pass criteria

All eight scenarios produce the expected result with no manual data cleanup required between
runs other than what each scenario states (fake provider is stateless/reseeded between scenarios
as needed).
