# Tasks: Nearby Place Discovery

**Input**: Design documents from `/specs/001-nearby-place-discovery/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/openapi.yaml, quickstart.md

**Tests**: Required, not optional — Nearby Constitution Principle VIII mandates automated tests
for every use case, infrastructure component with meaningful logic, and API endpoint; a task is
not "done" without its tests existing and passing.

**Organization**: Tasks are grouped by user story (spec.md priorities) so each story is
independently implementable, testable, and demonstrable.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: Maps the task to spec.md's US1–US7
- File paths are exact, per plan.md §2 project structure

## Path Conventions (per plan.md §2)

- Backend: `backend/src/Nearby.{Domain,Application,Infrastructure,Api}/`,
  `backend/tests/Nearby.{Domain,Application,Infrastructure,Api}.Tests/`
- Frontend: `frontend/src/app/{core,shared,features}/`

---

## Phase 1: Setup

**Purpose**: Repository/project initialization only — no business logic.

- [X] T001 Create the backend solution with four Clean Architecture projects
  (`Nearby.Domain`, `Nearby.Application`, `Nearby.Infrastructure`, `Nearby.Api`) and four
  matching test projects, wired so each project can only reference layers inward of it
  (plan.md §1–§2), in `backend/`
- [X] T002 [P] Initialize the Angular workspace with `core/`, `shared/`, `features/` folder
  scaffolding (plan.md §2, §13), in `frontend/src/app/`
- [X] T003 [P] Configure backend formatting/linting (`.editorconfig`, `dotnet format`), in
  `backend/`
- [X] T004 [P] Configure frontend linting/formatting (ESLint, Prettier), in `frontend/`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Cross-cutting infrastructure every user story depends on.

**⚠️ CRITICAL**: No user story task may begin until this phase is complete.

- [ ] T005 Configure the EF Core `DbContext` in `Nearby.Infrastructure` for SQL Server with
  NetTopologySuite spatial support (plan.md §4, research.md #4), in
  `backend/src/Nearby.Infrastructure/`
- [X] T006 Create the initial EF Core migration covering ASP.NET Core Identity tables plus
  Category (data-model.md) — the only entities that exist at Foundational time. *(Scope
  corrected during implementation: Place/Review/Favorite entities are created in T033/T056/T071
  respectively, so their tables, unique indexes, the `Review.Rating` check constraint, and the
  spatial index on `Place.Location` are added via each story's own follow-up migration, not here
  — consistent with EF Core's incremental-migration model and constitution Principle XIII.)*, in
  `backend/src/Nearby.Infrastructure/Migrations/`
- [ ] T007 [P] Seed the Category table with `supermarket`, `pharmacy`, `nursery`, `school`
  (spec FR-007, FR-028), in `backend/src/Nearby.Infrastructure/`
- [X] T008 Implement the global exception-handling middleware mapping every unhandled/domain
  exception to `problem+json` + `errorCode` + `correlationId`, with no internal details leaked
  (plan.md §11, spec FR-022/FR-023), in `backend/src/Nearby.Api/Middleware/`
- [X] T009 [P] Implement the correlation-ID middleware: read-or-generate, log-scope, and
  response-header propagation (plan.md §12, spec FR-024), in `backend/src/Nearby.Api/Middleware/`
- [X] T010 Configure structured JSON logging with no secrets/credentials/JWTs ever logged
  (plan.md §12, constitution Principle X), in `backend/src/Nearby.Api/`
- [X] T011 [P] Define the `IPlaceSearchProvider` and `IGeocodingProvider` interfaces (plan.md §7,
  constitution Principle XII), in `backend/src/Nearby.Application/Abstractions/`
- [X] T012 [P] Implement fake `IPlaceSearchProvider`/`IGeocodingProvider` test doubles for use
  across Application/Infrastructure/Api tests, seeded with at least one place per category
  (plan.md §7, §14, quickstart.md prerequisites), in `backend/tests/Nearby.TestSupport/`
- [X] T013 Configure ASP.NET Core Identity, including the password policy (≥8 chars, ≥1 upper,
  ≥1 lower, ≥1 digit — spec FR-001a) (plan.md §6), in `backend/src/Nearby.Infrastructure/Identity/`
  and `backend/src/Nearby.Api/`
- [X] T014 Configure JWT bearer authentication (15-minute access tokens) and the rotating,
  reuse-detected refresh-token storage scaffold (plan.md §6, research.md #7), in
  `backend/src/Nearby.Infrastructure/Auth/` and `backend/src/Nearby.Api/`
- [X] T015 [P] Configure the Redis connection and a fail-open cache wrapper (namespaced keys, no
  user-facing errors on Redis failure) (plan.md §10, constitution Principle XI), in
  `backend/src/Nearby.Infrastructure/Caching/` — not yet wired to any use case
- [X] T016 [P] Implement the Angular `core` auth token store skeleton and HTTP interceptors for
  bearer-token attachment, correlation-ID propagation, and standard-error-shape mapping (plan.md
  §12, §13), in `frontend/src/app/core/`
- [X] T017 [P] Implement the shared `error-page` and `empty-state` Angular components (plan.md
  §13), in `frontend/src/app/shared/`
- [X] T018 Configure CORS (restricted to the frontend origin) and HTTPS enforcement (plan.md
  §15), in `backend/src/Nearby.Api/`

**Checkpoint**: Foundation ready — user story implementation may now begin.

---

## Phase 3: User Story 1 - Register and Log In (Priority: P1) 🎯 MVP

**Goal**: A visitor can register, log in, and hold an authenticated session that unlocks rating,
reviewing, and favoriting elsewhere in the app.

**Independent Test**: Register a new account, log in, confirm the session persists across
requests until logout/expiry, confirm duplicate-email and wrong-credential attempts are rejected
with clear messages, and confirm an expired session prompts re-login rather than failing silently.

### Tests for User Story 1 (Required — constitution Principle VIII) ⚠️

- [ ] T019 [P] [US1] Contract test for `POST /auth/register` (success, duplicate email, weak
  password) in `backend/tests/Nearby.Api.Tests/AuthRegisterTests.cs`
- [ ] T020 [P] [US1] Contract test for `POST /auth/login` (success, invalid credentials — message
  does not reveal which field was wrong) in `backend/tests/Nearby.Api.Tests/AuthLoginTests.cs`
- [ ] T021 [P] [US1] Contract test for `POST /auth/refresh` (valid, expired, and reused-token
  cases) in `backend/tests/Nearby.Api.Tests/AuthRefreshTests.cs`
- [ ] T022 [P] [US1] Unit tests for the Register/Login/RefreshToken use cases in
  `backend/tests/Nearby.Application.Tests/AuthUseCaseTests.cs`

### Implementation for User Story 1

- [ ] T023 [P] [US1] Implement the `RegisterUser` use case enforcing FR-001/FR-001a in
  `backend/src/Nearby.Application/UseCases/Auth/RegisterUser.cs`
- [ ] T024 [P] [US1] Implement the `LoginUser` use case in
  `backend/src/Nearby.Application/UseCases/Auth/LoginUser.cs`
- [ ] T025 [P] [US1] Implement the `RefreshToken` use case with rotation and reuse detection
  (research.md #7) in `backend/src/Nearby.Application/UseCases/Auth/RefreshToken.cs`
- [ ] T026 [US1] Implement `AuthController` (`register`, `login`, `refresh`, `logout`) in
  `backend/src/Nearby.Api/Controllers/AuthController.cs` (depends on T023–T025)
- [ ] T027 [P] [US1] Implement the Angular `auth` feature (register/login forms and data service)
  in `frontend/src/app/features/auth/`
- [ ] T028 [US1] Wire the Angular `core` auth token store to live login/refresh calls with
  silent-refresh-on-401 in `frontend/src/app/core/` (depends on T016, T027)
- [ ] T029 [P] [US1] Implement the route guard gating rate/review/favorite actions behind login
  without gating page browsing (spec FR-019) in `frontend/src/app/core/`

**Checkpoint**: User Story 1 is fully functional and independently testable (registration/login
work even before any place data exists).

---

## Phase 4: User Story 2 - Discover Nearby Places from Current Location (Priority: P1) 🎯 MVP

**Goal**: A guest shares their current location, picks a category and radius, and sees nearby
places ordered by distance with ratings shown.

**Independent Test**: Grant location access, select "Supermarket" and a radius, confirm every
result is a supermarket within the radius, ordered nearest-to-farthest, each showing a rating or
"not yet rated".

### Tests for User Story 2 (Required) ⚠️

- [ ] T030 [P] [US2] Contract test for `GET /places/nearby` (category/radius filtering, distance
  ordering, 20-result cap) in `backend/tests/Nearby.Api.Tests/PlacesNearbyTests.cs`
- [ ] T031 [P] [US2] Integration test for the upsert-on-search flow and spatial radius/order
  query against a Testcontainers SQL Server instance in
  `backend/tests/Nearby.Infrastructure.Tests/PlaceRepositorySpatialTests.cs`
- [ ] T032 [P] [US2] Unit tests for the `SearchNearby` use case against the fake provider (T012)
  in `backend/tests/Nearby.Application.Tests/SearchNearbyUseCaseTests.cs`

### Implementation for User Story 2

- [ ] T033 [US2] Implement the `Place` entity and its repository interface (data-model.md) in
  `backend/src/Nearby.Domain/Place.cs` and `backend/src/Nearby.Application/Abstractions/IPlaceRepository.cs`,
  plus the EF Core migration adding the `Place` table with the unique index on
  `(ProviderName, ProviderPlaceId)` and a spatial index on `Location` (depends on T006)
- [ ] T034 [US2] Implement the EF Core `Place` repository, including the `STDistance`-based
  radius/order query (plan.md §9) in
  `backend/src/Nearby.Infrastructure/Persistence/PlaceRepository.cs` (depends on T033)
- [ ] T035 [P] [US2] Implement the Redis-caching decorator for `IPlaceSearchProvider` (plan.md
  §10) in `backend/src/Nearby.Infrastructure/Caching/CachedPlaceSearchProvider.cs` (depends on
  T011, T015)
- [ ] T036 [US2] Implement the `SearchNearby` use case: call provider → upsert into `Place` →
  spatial query → cap at 20 (plan.md §8) in
  `backend/src/Nearby.Application/UseCases/Search/SearchNearby.cs` (depends on T033, T034, T035)
- [ ] T037 [US2] Implement `GET /places/nearby` in
  `backend/src/Nearby.Api/Controllers/PlacesController.cs` (depends on T036)
- [ ] T038 [P] [US2] Implement the Angular `search` feature (category/radius selectors, browser
  geolocation capture, results list) and the shared `place-card`/`rating-stars`/`category-filter`/
  `radius-select` components in `frontend/src/app/features/search/` and
  `frontend/src/app/shared/`
- [ ] T039 [US2] Wire the `search` feature to `GET /places/nearby` in
  `frontend/src/app/features/search/` (depends on T038, T037)

**Checkpoint**: User Story 2 is fully functional and independently testable (guest current-location
search works end-to-end).

---

## Phase 5: User Story 3 - Discover Nearby Places by Address Search (Priority: P1) 🎯 MVP

**Goal**: A guest who cannot or does not want to share device location instead searches by
address and gets the identical discovery experience centered on the resolved point.

**Independent Test**: Enter a resolvable address, confirm disambiguation/resolution to a point,
confirm the resulting search behaves identically to Story 2's; enter an unresolvable address and
confirm a clear message with a path to switch to current-location search.

### Tests for User Story 3 (Required) ⚠️

- [ ] T040 [P] [US3] Contract test for `GET /places/geocode` (resolves, disambiguates multiple
  matches, unresolvable address) in `backend/tests/Nearby.Api.Tests/PlacesGeocodeTests.cs`
- [ ] T041 [P] [US3] Unit tests for the `Geocode` use case against the fake provider in
  `backend/tests/Nearby.Application.Tests/GeocodeUseCaseTests.cs`

### Implementation for User Story 3

- [ ] T042 [US3] Implement the `Geocode` use case in
  `backend/src/Nearby.Application/UseCases/Search/Geocode.cs` (depends on T011)
- [ ] T043 [P] [US3] Implement the Redis-caching decorator for `IGeocodingProvider` (plan.md §10)
  in `backend/src/Nearby.Infrastructure/Caching/CachedGeocodingProvider.cs` (depends on T015)
- [ ] T044 [US3] Implement `GET /places/geocode` in
  `backend/src/Nearby.Api/Controllers/PlacesController.cs` (depends on T042, T043)
- [ ] T045 [P] [US3] Implement the Angular address-search input and candidate-disambiguation UI
  in `frontend/src/app/features/search/` (depends on T038)
- [ ] T046 [US3] Wire address search to `GET /places/geocode` and reuse the Story 2 results flow,
  centered on the resolved point, in `frontend/src/app/features/search/` (depends on T045, T039,
  T044)

**Checkpoint**: User Story 3 is fully functional and independently testable.

---

## Phase 6: User Story 4 - View Place Details (Priority: P2)

**Goal**: A user opens a place from results to see its full details, including existing reviews.

**Independent Test**: Select a place from a results list and confirm its detail view shows name,
category, address, distance, average rating, and reviews (or a review empty state).

### Tests for User Story 4 (Required) ⚠️

- [ ] T047 [P] [US4] Contract test for `GET /places/{id}` (found, not found, no-reviews empty
  state) in `backend/tests/Nearby.Api.Tests/PlaceDetailsTests.cs`
- [ ] T048 [P] [US4] Unit tests for the `GetPlaceDetails` use case in
  `backend/tests/Nearby.Application.Tests/GetPlaceDetailsUseCaseTests.cs`

### Implementation for User Story 4

- [ ] T049 [US4] Implement the `GetPlaceDetails` use case in
  `backend/src/Nearby.Application/UseCases/Places/GetPlaceDetails.cs` (depends on T033)
- [ ] T050 [US4] Implement `GET /places/{id}` in
  `backend/src/Nearby.Api/Controllers/PlacesController.cs` (depends on T049)
- [ ] T051 [P] [US4] Implement the Angular `place-details` feature (details view with a reviews
  empty state) in `frontend/src/app/features/place-details/` (depends on T017)
- [ ] T052 [US4] Wire `place-details` to `GET /places/{id}`, navigable from the results list, in
  `frontend/src/app/features/place-details/` (depends on T051, T050, T039)

**Checkpoint**: User Story 4 is fully functional and independently testable.

---

## Phase 7: User Story 5 - Rate and Review a Place (Priority: P2)

**Goal**: An authenticated user rates and optionally reviews a place; ratings roll up into the
place's average rating.

**Independent Test**: Log in, open a place, submit a rating (with and without text), confirm it
appears and updates the average rating; confirm an out-of-range rating is rejected; confirm a
second submission updates rather than duplicates the review; confirm an unauthenticated attempt
is redirected to login; confirm no user can modify another user's review.

### Tests for User Story 5 (Required) ⚠️

- [ ] T053 [P] [US5] Contract test for `POST /places/{id}/reviews` (valid rating, out-of-range
  rejected, unauthenticated 401, resubmission upserts) in
  `backend/tests/Nearby.Api.Tests/ReviewsTests.cs`
- [ ] T054 [P] [US5] Contract test for `DELETE /places/{id}/reviews` (deletes caller's own
  review; no operation exists that can target another user's review) in
  `backend/tests/Nearby.Api.Tests/ReviewsDeleteTests.cs`
- [ ] T055 [P] [US5] Unit tests for `SubmitReview`/`DeleteReview` covering ownership and
  rating-range enforcement in `backend/tests/Nearby.Application.Tests/ReviewUseCaseTests.cs`

### Implementation for User Story 5

- [ ] T056 [US5] Implement the `Review` entity and repository interface, including the unique
  `(UserId, PlaceId)` rule (data-model.md) in `backend/src/Nearby.Domain/Review.cs` and
  `backend/src/Nearby.Application/Abstractions/IReviewRepository.cs`, plus the EF Core migration
  adding the `Review` table with its unique index and a check constraint on `Rating` (1–5)
  (depends on T033)
- [ ] T057 [US5] Implement the EF Core `Review` repository, recalculating
  `Place.AverageRating`/`ReviewCount` in the same transaction as each write (plan.md §16) in
  `backend/src/Nearby.Infrastructure/Persistence/ReviewRepository.cs` (depends on T056)
- [ ] T058 [US5] Implement the `SubmitReview` use case: upsert by `(UserId, PlaceId)`, validate
  rating range (spec FR-014, FR-015a) in
  `backend/src/Nearby.Application/UseCases/Reviews/SubmitReview.cs` (depends on T056, T057)
- [ ] T059 [US5] Implement the `DeleteReview` use case, owner-only (spec FR-018) in
  `backend/src/Nearby.Application/UseCases/Reviews/DeleteReview.cs` (depends on T056, T057)
- [ ] T060 [US5] Implement `POST`/`DELETE /places/{id}/reviews`, authenticated, in
  `backend/src/Nearby.Api/Controllers/ReviewsController.cs` (depends on T058, T059)
- [ ] T061 [P] [US5] Implement the Angular rating/review submission UI in
  `frontend/src/app/features/place-details/` (depends on T051)
- [ ] T062 [US5] Wire review submission to the API and refresh the displayed rating on success in
  `frontend/src/app/features/place-details/` (depends on T061, T060)

**Checkpoint**: User Story 5 is fully functional and independently testable.

---

## Phase 8: User Story 7 - Graceful Handling of Empty Results and Failures (Priority: P2)

**Goal**: Zero-result searches, denied/unavailable location, unresolvable addresses, and
unexpected/provider failures all produce clear, friendly messaging instead of a broken screen.

**Independent Test**: Simulate each failure mode (empty results, denied location permission,
unresolvable address, provider outage) and confirm each produces a distinct, friendly message,
never a crash or exposed technical detail.

### Tests for User Story 7 (Required) ⚠️

- [ ] T063 [P] [US7] Integration test: simulated external-provider outage returns a friendly
  502/503 for a never-searched location, while a location searched within the cache TTL still
  returns cached results (plan.md §10, spec FR-025, SC-010) in
  `backend/tests/Nearby.Infrastructure.Tests/ProviderOutageCacheTests.cs` (depends on T035, T043)
- [ ] T064 [P] [US7] Contract test: an empty nearby-search result returns 200 with an empty array,
  not an error, in `backend/tests/Nearby.Api.Tests/PlacesNearbyEmptyTests.cs` (depends on T037)

### Implementation for User Story 7

- [ ] T065 [US7] Add empty-result and friendly-outage-message handling to the `SearchNearby` and
  `Geocode` use cases (spec FR-020, FR-021, FR-025) in
  `backend/src/Nearby.Application/UseCases/Search/` (depends on T036, T042)
- [ ] T066 [P] [US7] Implement Angular empty-state and location-permission-denied/
  unresolvable-address messaging, using the shared `empty-state` component, in
  `frontend/src/app/features/search/` (depends on T017, T039, T046)
- [ ] T067 [P] [US7] Wire the shared `error-page` component to the `core` error interceptor for
  unexpected failures, always surfacing the `correlationId` (spec SC-006) in
  `frontend/src/app/core/` (depends on T016, T017)

**Checkpoint**: User Story 7 is fully functional and independently testable by simulating each
failure mode against Stories 2/3.

---

## Phase 9: User Story 6 - Favorite a Place (Priority: P3)

**Goal**: An authenticated user saves/removes places from their favorites, with no duplicates.

**Independent Test**: Log in, favorite a place, confirm it appears in favorites; favorite it
again and confirm no duplicate; remove it and confirm it disappears; confirm an unauthenticated
attempt is redirected to login.

### Tests for User Story 6 (Required) ⚠️

- [ ] T068 [P] [US6] Contract test for `POST`/`DELETE /places/{id}/favorite` (idempotent
  add/remove, no duplicates, unauthenticated 401) in
  `backend/tests/Nearby.Api.Tests/FavoritesTests.cs`
- [ ] T069 [P] [US6] Contract test for `GET /favorites` (lists only the caller's favorites) in
  `backend/tests/Nearby.Api.Tests/FavoritesListTests.cs`
- [ ] T070 [P] [US6] Unit tests for `AddFavorite`/`RemoveFavorite`/`ListFavorites`, including
  duplicate prevention (spec FR-017), in
  `backend/tests/Nearby.Application.Tests/FavoriteUseCaseTests.cs`

### Implementation for User Story 6

- [ ] T071 [US6] Implement the `Favorite` entity and repository interface, including the unique
  `(UserId, PlaceId)` rule (data-model.md) in `backend/src/Nearby.Domain/Favorite.cs` and
  `backend/src/Nearby.Application/Abstractions/IFavoriteRepository.cs`, plus the EF Core migration
  adding the `Favorite` table with its unique index (depends on T033)
- [ ] T072 [US6] Implement the EF Core `Favorite` repository in
  `backend/src/Nearby.Infrastructure/Persistence/FavoriteRepository.cs` (depends on T071)
- [ ] T073 [US6] Implement the idempotent `AddFavorite`/`RemoveFavorite`/`ListFavorites` use
  cases in `backend/src/Nearby.Application/UseCases/Favorites/` (depends on T071, T072)
- [ ] T074 [US6] Implement `POST`/`DELETE /places/{id}/favorite` and `GET /favorites`,
  authenticated, in `backend/src/Nearby.Api/Controllers/FavoritesController.cs` (depends on T073)
- [ ] T075 [P] [US6] Implement the Angular `favorites` feature (favorite toggle + favorites list
  page) in `frontend/src/app/features/favorites/` (depends on T051, T039)
- [ ] T076 [US6] Wire the `favorites` feature to the API in
  `frontend/src/app/features/favorites/` (depends on T075, T074)

**Checkpoint**: User Story 6 is fully functional and independently testable.

---

## Phase 10: Polish & Cross-Cutting Concerns

**Purpose**: Hardening and validation spanning all stories (plan.md §17 Phase G).

- [ ] T077 [P] Security hardening: add rate limiting to `/auth/login` and `/auth/register`
  (plan.md §15, Technical Risk 6 — **pending developer approval**, plan.md Decisions Requiring
  Developer Approval #4) in `backend/src/Nearby.Api/`
- [ ] T078 [P] Performance validation: load-test the spatial nearby-search query against a
  realistic place volume (plan.md §16, Technical Risk 4)
- [ ] T079 [P] Run the full `quickstart.md` validation (all 8 scenarios) end-to-end
- [ ] T080 [P] Accessibility pass on shared Angular components (`rating-stars`, `place-card`,
  `empty-state`, `error-page`) using Angular CDK a11y primitives (plan.md §13)
- [ ] T081 [P] Document local dev setup (SQL Server, Redis, fake provider) referencing
  `quickstart.md`, in `README.md`
- [ ] T082 Verify no secrets are committed and that the JWT signing key, SQL Server connection
  string, Redis connection string, and external provider API key are all sourced from
  environment/user-secrets/a secrets manager (constitution Principle XVII)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — starts immediately.
- **Foundational (Phase 2)**: Depends on Setup — **blocks every user story**.
- **User Stories (Phase 3–9)**: All depend on Foundational. Ordered here by spec.md priority
  (P1: US1, US2, US3 → P2: US4, US5, US7 → P3: US6); within a priority tier, stories are
  independent of each other and may be built in any order or in parallel.
- **Polish (Phase 10)**: Depends on all desired user stories being complete.

### User Story Dependencies

- **US1 (P1)**: No dependency on other stories. Independently testable immediately after
  Foundational.
- **US2 (P1)**: No dependency on other stories (browsing is unauthenticated per FR-019).
- **US3 (P1)**: Reuses US2's results-rendering flow (T039) but is independently testable via its
  own geocode contract/UI; treat as "integrates with, not blocked by" US2.
- **US4 (P2)**: Needs `Place` (introduced in US2, T033) to have detail data to show; practically
  sequenced after US2.
- **US5 (P2)**: Needs US1 (authentication) and US4 (a details surface to submit from).
- **US7 (P2)**: Hardens behavior already exhibited by US2/US3; sequence after those, in parallel
  with US4/US5.
- **US6 (P3)**: Needs US1 (authentication) and US4 (a details surface to favorite from).

### Within Each User Story

- Tests written first, confirmed to fail, then implementation (constitution Principle VIII).
- Entities/repositories before use cases; use cases before API endpoints; backend endpoint before
  the Angular wiring task that calls it.
- Story is not complete until its Checkpoint's independent test passes.

### Parallel Opportunities

- All Setup tasks marked [P] run in parallel.
- All Foundational tasks marked [P] run in parallel (T007, T009, T011, T012, T015, T016, T017).
- Once Foundational completes, US1, US2, and US3 (all P1) can be staffed and built in parallel;
  likewise US4, US5, and US7 (P2) once their story-level dependencies above are met.
- Within a story, all [P]-marked test tasks run in parallel; independent-file implementation
  tasks (e.g., T023/T024/T025 in US1) run in parallel.

---

## Parallel Example: User Story 2

```bash
# Tests together:
Task: "Contract test for GET /places/nearby in backend/tests/Nearby.Api.Tests/PlacesNearbyTests.cs"
Task: "Integration test for upsert-on-search + spatial query in backend/tests/Nearby.Infrastructure.Tests/PlaceRepositorySpatialTests.cs"
Task: "Unit tests for SearchNearby use case in backend/tests/Nearby.Application.Tests/SearchNearbyUseCaseTests.cs"

# Independent-file implementation in parallel:
Task: "Implement Redis-caching decorator for IPlaceSearchProvider in backend/src/Nearby.Infrastructure/Caching/CachedPlaceSearchProvider.cs"
Task: "Implement Angular search feature + shared components in frontend/src/app/features/search/ and frontend/src/app/shared/"
```

---

## Implementation Strategy

### MVP First (User Stories 1–3, all P1)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational (blocks everything).
3. Complete Phase 3 (US1), Phase 4 (US2), Phase 5 (US3) — spec.md designates all three as P1;
   together they are the minimum viable product (auth + both discovery paths).
4. **STOP and VALIDATE**: run `quickstart.md` Scenarios 1, 2, and 4 (steps 1–2 only).
5. Deploy/demo if ready.

### Incremental Delivery

1. Setup + Foundational → foundation ready.
2. US1 + US2 + US3 → MVP (guest and authenticated core discovery) → validate → deploy/demo.
3. US4 → place details → validate → deploy/demo.
4. US5 → ratings/reviews → validate → deploy/demo.
5. US7 → resilience/empty states hardened → validate → deploy/demo.
6. US6 → favorites → validate → deploy/demo.
7. Phase 10 → hardening/polish → final validate → deploy/demo.

### Parallel Team Strategy

1. Team completes Setup + Foundational together.
2. Once Foundational is done: Developer A takes US1, Developer B takes US2, Developer C takes
   US3 — all independent.
3. Once US1/US2/US3 land: Developer A takes US4 → US5, Developer B takes US7, Developer C takes
   US6 (after US1/US4 land, since it depends on both).

---

## Notes

- [P] tasks = different files, no unmet dependency.
- [Story] label maps every user-story-phase task to its spec.md story for traceability.
- Tests are mandatory here (constitution Principle VIII) — do not skip the "Tests" subsection of
  any phase.
- Commit after each task or logical group.
- Stop at any Checkpoint to validate that story independently before continuing.
- Avoid: vague tasks, same-file conflicts marked [P], cross-story dependencies that break a
  story's independent testability.
