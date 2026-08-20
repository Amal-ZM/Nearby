# Phase 1 Data Model: Nearby Place Discovery

Derived from `spec.md` Key Entities and Functional Requirements, and `research.md` decisions #2
and #4. This describes the Domain model (entities, attributes, relationships, validation rules,
indexes) — not EF Core mapping code, which belongs to the Infrastructure layer during
implementation.

## Entity: User

Represents a registered account holder (backed by ASP.NET Core Identity per constitution
Principle VI; Identity's own fields — password hash, security stamp, lockout state — are not
re-specified here since they are supplied by the Identity framework).

| Field | Type | Rules |
|---|---|---|
| Id | unique identifier | Primary key (Identity user id) |
| Email | string | Required, unique, valid email format (FR-001) |
| DisplayName | string | Required, non-empty |
| PasswordHash | (managed by Identity) | Min 8 chars, ≥1 upper, ≥1 lower, ≥1 digit enforced at registration (FR-001a); never stored/logged in plain text |
| CreatedAt | datetime (UTC) | Set on registration |

**Relationships**: One User has many Reviews; one User has many Favorites.

**Notes**: No per-user search-location history is stored (FR-029) — User has no relationship to
search queries.

## Entity: Category

Classification for a Place.

| Field | Type | Rules |
|---|---|---|
| Id | unique identifier | Primary key |
| Key | string | Required, unique, stable machine key (e.g., `supermarket`, `pharmacy`, `nursery`, `school`) — extensible list (FR-028) |
| DisplayName | string | Required, user-facing label |

**Relationships**: One Category classifies many Places.

**Seed data**: Supermarket, Pharmacy, Nursery, School (FR-007). Additional categories may be
added later without changing this schema (FR-028).

## Entity: Place

A discoverable location, sourced from an external provider and persisted locally on first
encounter (research.md #2).

| Field | Type | Rules |
|---|---|---|
| Id | unique identifier | Primary key (local identity, referenced by Review/Favorite) |
| ProviderName | string | Required — identifies which external provider supplied this place |
| ProviderPlaceId | string | Required — provider's own identifier for the place |
| Name | string | Required, non-empty |
| CategoryId | FK → Category | Required |
| Address | string | Required, human-readable |
| Location | geography (point) | Required; spatial-indexed (research.md #4); used for FR-009/FR-010/FR-011 |
| AverageRating | decimal, nullable | Derived/denormalized from this Place's Reviews; null/absent = "not yet rated" (FR-012) |
| ReviewCount | integer | Derived/denormalized count of Reviews, defaults 0 |

**Constraints**: Unique index on `(ProviderName, ProviderPlaceId)` — prevents duplicate rows for
the same real-world place (research.md #2). Spatial index on `Location`.

**Relationships**: Belongs to one Category; has many Reviews; can be Favorited by many Users.

**Lifecycle note**: `AverageRating`/`ReviewCount` are recalculated whenever a Review for this
Place is created, updated, or deleted (FR-014, FR-015a).

## Entity: Review

An authenticated user's evaluation of a place: a numeric rating with optional text, per spec
Assumption ("rating is always submitted together with a review record").

| Field | Type | Rules |
|---|---|---|
| Id | unique identifier | Primary key |
| UserId | FK → User | Required |
| PlaceId | FK → Place | Required |
| Rating | integer | Required, 1–5 inclusive (FR-014); out-of-range rejected before persistence |
| Text | string, nullable | Optional; empty/omitted allowed (rating-only review) |
| CreatedAt | datetime (UTC) | Set on first submission |
| UpdatedAt | datetime (UTC), nullable | Set when the user edits their existing review (FR-015a) |

**Constraints**: Unique index on `(UserId, PlaceId)` — enforces at most one review per user per
place (FR-015a); a repeat submission updates this row rather than inserting a new one.

**Authorization rule** (enforced in Application layer, not just UI): only the review's own
`UserId` may update or delete it (FR-018).

**Relationships**: Belongs to one User and one Place.

## Entity: Favorite

A saved association between a User and a Place.

| Field | Type | Rules |
|---|---|---|
| Id | unique identifier | Primary key |
| UserId | FK → User | Required |
| PlaceId | FK → Place | Required |
| CreatedAt | datetime (UTC) | Set when favorited |

**Constraints**: Unique index on `(UserId, PlaceId)` — prevents duplicate favorites (FR-017).

**Authorization rule**: only the owning `UserId` may remove a given Favorite row (FR-018).

**Relationships**: Belongs to one User and one Place.

## Entity Relationship Summary

```text
User (1) ──< Review >── (1) Place ── (1) >── Category
User (1) ──< Favorite >── (1) Place
```

## Validation Rules Cross-Reference

| Rule | Enforced by | Source |
|---|---|---|
| Email unique, valid format | User (Identity) | FR-001 |
| Password ≥8 chars, upper+lower+digit | User (Identity) registration | FR-001a |
| Radius ∈ {1, 3, 5, 10, 25} km | Application-layer request validation (not a Place/DB constraint) | FR-008 |
| Category is one of the extensible Category list | Application-layer validation against Category table | FR-007, FR-028 |
| Rating ∈ [1, 5] | Review entity / Application validation | FR-014 |
| At most one Review per (User, Place) | Review unique index + upsert application logic | FR-015a |
| At most one Favorite per (User, Place) | Favorite unique index | FR-017 |
| Only owner may edit/delete their Review/Favorite | Application-layer authorization check | FR-018 |
| Result set capped at 20 places, nearest-first | Application-layer query (top-20 by `STDistance`) | FR-011, FR-011a |
| No per-user search-location persistence | No such field/entity exists in this model | FR-029 |
