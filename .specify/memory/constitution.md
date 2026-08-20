<!--
Sync Impact Report
==================
Version change: TEMPLATE → 1.0.0 (initial ratification)
Modified principles: n/a (first concrete adoption; all principles newly defined)
Added sections:
  - Core Principles I–XVII (Specification-First Development; Specification Precedes
    Implementation; Separation of Requirements/Architecture/Implementation/Verification;
    Clean Architecture for the Backend; SOLID & Dependency Inversion; Secure Authentication &
    Authorization; Input Validation & Web Vulnerability Protection; Testability & Automated
    Testing; AI-Assisted Development with Mandatory Human Review; Observability, Structured
    Logging & Correlation IDs; Appropriate Redis Caching; Provider-Independent Location/Place
    Abstractions; Database Integrity & EF Core Practices; Maintainable Angular Architecture &
    Reusable Components; Performance & Scalability; Consistent API Error Handling; No Secrets
    in Source Control)
  - Technology Stack & Architecture Constraints
  - Development Workflow & Quality Gates
  - Governance
Removed sections: none (template placeholders replaced with concrete content)
Deferred TODOs: none
Templates requiring follow-up: none — plan/spec/tasks templates consume this document at
  runtime and were not modified by this command per scope guard.
-->

# Nearby Constitution

## Core Principles

### I. Specification-First Development (GitHub Spec Kit)
All work MUST flow through the GitHub Spec Kit lifecycle
(`/speckit-constitution` → `/speckit-specify` → `/speckit-clarify` → `/speckit-plan` →
`/speckit-tasks` → `/speckit-analyze` → `/speckit-implement`). No stage may be skipped, and
later stages MUST NOT contradict artifacts produced by earlier stages without an explicit,
documented amendment to those artifacts.
**Rationale**: Nearby integrates several non-trivial subsystems (geospatial search, external
place providers, auth, caching). Without an enforced, ordered workflow, implementation drifts
from intent and rework compounds across the stack.

### II. Specification Precedes Implementation
No feature, endpoint, UI component, schema change, or infrastructure change may be implemented
until a corresponding specification exists and has been reviewed. Code changes that lack a
traceable spec/plan/task reference MUST be rejected in review.
**Rationale**: A location-discovery product touches personal data (user location) and external
APIs; specifying behavior, data handling, and edge cases up front prevents ambiguous or unsafe
implementations from being built first and questioned later.

### III. Separation of Requirements, Architecture, Implementation, and Verification
Each artifact type owns a distinct concern and MUST NOT blend with another:
- **Requirements** (`spec.md`): the observable "what" and "why," free of technology choices.
- **Architecture** (`plan.md`): the "how," including technology mapping, component boundaries,
  and data flow.
- **Implementation** (code + `tasks.md`): execution of the plan, task by task.
- **Verification** (tests, checklists, `/speckit-analyze`): independent confirmation that
  implementation satisfies requirements and architecture.
Changing one layer (e.g., discovering a requirement is infeasible during implementation) MUST
trigger an explicit update to the upstream artifact rather than a silent code-only fix.
**Rationale**: Conflating these layers is the most common source of scope creep and undetected
regressions; keeping them distinct makes each one independently reviewable and auditable.

### IV. Clean Architecture for the Backend
The ASP.NET Core Web API MUST be organized into distinct layers with a strict, inward-only
dependency direction: **Domain** (entities, value objects, domain rules — no framework
dependencies) → **Application** (use cases, orchestration, interfaces/ports) → **Infrastructure**
(EF Core, Redis, Identity, external HTTP clients — implements Application interfaces) →
**API/Presentation** (controllers/endpoints, DTOs, request/response mapping). Outer layers MAY
depend on inner layers; inner layers MUST NOT reference outer layers or framework-specific types.
**Rationale**: Isolating domain and application logic from ASP.NET Core, EF Core, and Redis
specifics keeps business rules testable without infrastructure, and allows infrastructure
components (e.g., the place-provider client, the cache) to be swapped without touching business
logic.

### V. SOLID Principles & Dependency Inversion
Backend and frontend code MUST follow SOLID design: single-responsibility classes/services,
open/closed extension points, Liskov-safe abstractions, interface segregation, and dependency
inversion via constructor-injected interfaces/abstract classes rather than concrete
infrastructure types. Application and Domain layers MUST depend only on interfaces they define;
Infrastructure MUST implement those interfaces and be registered through dependency injection.
**Rationale**: Dependency inversion is what makes Principle IV enforceable in practice — it is
the mechanism, not just an aspiration — and SOLID discipline keeps individual units small enough
to specify, implement, and test independently.

### VI. Secure Authentication & Authorization
Authentication MUST use ASP.NET Core Identity for credential and user management, with
JWT bearer tokens for API authentication. Every API endpoint MUST have an explicit
authorization policy (including endpoints intentionally open to anonymous users, which MUST be
marked as such deliberately, not by omission). Tokens MUST have bounded lifetimes with a defined
refresh strategy; password storage MUST use Identity's built-in hashing — custom credential
storage or hashing is prohibited.
**Rationale**: User accounts and saved locations are sensitive; ad-hoc or inconsistent auth
checks are a leading cause of broken-access-control vulnerabilities (OWASP A01).

### VII. Input Validation & Protection Against Common Web Vulnerabilities
All external input (API request bodies, query parameters, route values, uploaded data) MUST be
validated at the API boundary before use. The application MUST use parameterized queries/EF Core
LINQ (never raw string-concatenated SQL), output-encode any user-influenced content rendered in
Angular templates, enforce HTTPS and appropriate CORS restrictions, and apply anti-forgery/CSRF
protections where cookie-based flows are used. Address and coordinate inputs from users MUST be
validated for type, range, and format before being sent to persistence or to external providers.
**Rationale**: Nearby accepts free-text address search and geolocation input directly from
users and forwards derived values to a database and third-party APIs — an unvalidated path from
user input to SQL or an external call is a direct injection and data-integrity risk.

### VIII. Testability & Automated Testing
Every Application-layer use case MUST have automated unit tests covering its business logic in
isolation (dependencies mocked/faked via the interfaces required by Principle V). Infrastructure
components with meaningful logic (e.g., caching behavior, external provider adapters) MUST have
integration tests. API endpoints MUST have contract/integration tests covering success and key
failure paths. Angular components and services with non-trivial logic MUST have unit tests.
Code implementing a task is not "done" until its associated tests exist and pass; tests MUST NOT
be deferred to a later, separate task.
**Rationale**: Automated tests are the primary verification mechanism required by Principle III
and the safety net that lets AI-assisted contributions (Principle IX) be trusted.

### IX. AI-Assisted Development with Mandatory Human Review
AI tools (including this assistant) MAY be used to draft specifications, plans, tasks, code, and
tests. Every AI-generated artifact MUST be reviewed and explicitly approved by a human before it
is merged or advances to the next Spec Kit stage. AI-generated code MUST pass the same review,
testing, and quality gates as human-written code — no exemption for provenance. The human
reviewer is accountable for correctness, security, and architectural fit regardless of how the
change was produced.
**Rationale**: AI assistance accelerates drafting but does not carry accountability or full
context of intent; unreviewed AI output merged directly into the codebase is how silent
correctness and security regressions enter a project like this.

### X. Observability, Structured Logging & Correlation IDs
The backend MUST emit structured (machine-parseable, e.g., JSON) logs rather than free-text
strings. Every inbound API request MUST be assigned or propagate a correlation ID, which MUST be
included in all log entries produced while handling that request and returned to the caller
(e.g., as a response header) for cross-system troubleshooting. Logs MUST NOT contain secrets,
full credentials, or raw JWTs. Significant failures (unhandled exceptions, external provider
errors, cache failures) MUST be logged with enough context to diagnose without reproducing.
**Rationale**: With a frontend, API, database, cache, and external place providers in the
request path, correlation IDs are what make it possible to trace a single user request across
components when something goes wrong.

### XI. Appropriate Use of Redis Caching
Redis MUST be used only for genuinely cacheable data: results that are expensive or slow to
recompute/fetch (e.g., external place-provider responses, geocoding results) and tolerant of
brief staleness. Every cache entry MUST have an explicit expiration policy appropriate to how
quickly the underlying data can change. Redis MUST NOT be used as a system of record — the
application MUST remain correct (possibly slower) if the cache is empty or unavailable, and
cache failures MUST NOT surface as user-facing errors. Cache keys MUST be namespaced to avoid
collisions across features.
**Rationale**: Misused caching (stale authoritative data, unbounded TTLs, cache-as-database)
causes hard-to-reproduce bugs; treating Redis strictly as a performance optimization keeps it
safe to add, change, or remove.

### XII. Provider-Independent Location & Place Abstractions
All access to external location, geocoding, or place-search providers (e.g., mapping/places
APIs) MUST go through an application-defined abstraction (interface/port per Principle V), with
provider-specific implementations living in Infrastructure. Application and Domain code MUST NOT
reference a specific provider's SDK, request/response shapes, or API keys directly. Provider
abstractions MUST be designed so a fake/stub implementation can be substituted in tests without
network access.
**Rationale**: The nearby-search feature is inherently dependent on third-party data; coupling
business logic to one provider's API would make the provider a single point of failure and make
core search logic untestable without live network calls.

### XIII. Database Integrity & Entity Framework Core Practices
SQL Server schema changes MUST be made through EF Core migrations checked into source control —
no manual, undocumented schema edits. Entities MUST enforce data integrity via appropriate
constraints (required fields, foreign keys, indexes on frequently queried and geospatial
columns). Queries MUST avoid patterns known to cause correctness or performance issues (e.g.,
N+1 query patterns, unbounded result sets on list endpoints, tracking queries used only for
reads). Destructive migrations (column/table drops, type-narrowing changes) MUST be called out
explicitly in the associated plan/task.
**Rationale**: Location and account data must remain consistent and query-efficient as the
dataset of places and users grows; undisciplined migrations and queries are difficult to unwind
once deployed.

### XIV. Maintainable Angular Architecture & Reusable Components
The Angular frontend MUST be organized into cohesive, feature-oriented modules/areas with clear
boundaries between presentation components, state/data services, and API client code. Shared UI
elements (e.g., place cards, category filters, map/list toggles) MUST be built as reusable,
independently testable components rather than duplicated per feature. Components MUST NOT call
backend APIs directly from templates or presentation logic — API access MUST go through
injectable services. State that is shared across features MUST be managed explicitly, not
implied by component ordering or timing.
**Rationale**: Nearby's core UI patterns (search, filter by category, list/map results) repeat
across supermarkets, pharmacies, nurseries, and schools; a reusable component structure prevents
four parallel, drifting implementations of the same interaction.

### XV. Performance & Scalability
Endpoints and queries that scale with user location density (nearby search) MUST use
appropriate geospatial indexing/query strategies rather than full-table scans, and MUST paginate
or bound result set sizes. Plans introducing a new data access pattern or external call on a
user-facing path MUST state its expected latency/load characteristics and caching strategy
(Principle XI) before implementation. Frontend changes MUST avoid blocking the UI thread on
network calls and MUST provide loading/error states for location and search operations.
**Rationale**: Nearby-search is a latency-sensitive, high-frequency operation by design; without
explicit performance consideration at the planning stage, the feature that defines the product
is also the one most likely to degrade under real usage.

### XVI. Consistent API Error Handling
The Web API MUST return errors in a single, consistent shape (e.g., a standard problem-details
format) across all endpoints, with appropriate HTTP status codes and a machine-readable error
code distinct from the human-readable message. Unhandled exceptions MUST be caught by centralized
middleware, logged with their correlation ID (Principle X), and translated into the standard
error shape — internal exception details MUST NOT be leaked to clients. The Angular client MUST
handle the standard error shape uniformly rather than parsing ad-hoc per-endpoint error formats.
**Rationale**: Inconsistent error formats force the frontend to special-case every endpoint and
make it easy to accidentally leak stack traces or internal details to users.

### XVII. No Secrets or Credentials in Source Control
Connection strings, JWT signing keys, Identity secrets, external provider API keys, and any other
credentials MUST NOT be committed to source control in any form (including config files, sample
files with real values, or code comments). Secrets MUST be supplied via environment variables,
user secrets (local development), or a secrets manager/vault (deployed environments), and
referenced by configuration keys in versioned files. Any secret that is accidentally committed
MUST be treated as compromised and rotated, not just removed from the file.
**Rationale**: This is a non-negotiable, zero-tolerance baseline — a leaked database credential
or provider API key can compromise user data or incur unbounded third-party billing.

## Technology Stack & Architecture Constraints

The following technology choices are fixed baseline decisions for Nearby and MUST be assumed by
all specifications and plans unless a future amendment changes them:

- **Frontend**: Angular, structured per Principle XIV.
- **Backend**: ASP.NET Core Web API, structured per Clean Architecture (Principle IV).
- **Persistence**: SQL Server, accessed via Entity Framework Core (Principle XIII).
- **Caching**: Redis, used per Principle XI.
- **Identity & Auth**: ASP.NET Core Identity with JWT bearer authentication (Principle VI).
- **Logging**: Structured logging with correlation IDs (Principle X).
- **Testing**: Automated unit, integration, and contract tests across frontend and backend
  (Principle VIII).
- **Location/place data**: Accessed exclusively through provider-abstraction interfaces
  (Principle XII); no direct third-party SDK usage outside Infrastructure.

Introducing a new technology (e.g., an additional datastore, a new frontend state library) or
replacing one of the above requires a constitution amendment (see Governance) plus an updated
plan — it MUST NOT be introduced ad hoc within a feature plan alone.

## Development Workflow & Quality Gates

1. **Spec Kit gate**: A feature MUST have an approved `spec.md` before `/speckit-plan` is run, an
   approved `plan.md` before `/speckit-tasks` is run, and a generated `tasks.md` before
   `/speckit-implement` is run. `/speckit-clarify` and `/speckit-analyze` MUST be used whenever
   the spec contains ambiguity or before implementation begins on a non-trivial feature.
2. **Review gate**: Every code change MUST be reviewed by a human before merge, regardless of
   whether it was authored by a person or an AI assistant (Principle IX). Review MUST confirm
   traceability to a spec/plan/task, adherence to Clean Architecture and SOLID (Principles IV–V),
   and presence of required tests (Principle VIII).
3. **Security gate**: Changes touching authentication, authorization, input handling, or secrets
   configuration MUST be reviewed against Principles VI, VII, and XVII specifically before merge.
4. **Test gate**: Automated tests MUST pass before merge. A task is not complete until its tests
   exist and pass; a failing or missing test blocks the merge, it does not become a follow-up
   task.
5. **Definition of done**: A task is done only when its implementation, tests, structured
   logging (where applicable), and error handling (Principle XVI) are all in place — partial
   implementations MUST NOT be marked complete.

## Governance

This constitution supersedes ad hoc practice for all Nearby specifications, plans, tasks, and
code review. Where this document and any other project guidance conflict, this constitution
governs.

**Amendment procedure**: Amendments are proposed via `/speckit-constitution`, describing the
change and rationale. An amendment MUST update the version per the policy below, update
`LAST_AMENDED_DATE`, and record its effect in the Sync Impact Report at the top of this file.
Principle removals or redefinitions that narrow existing guarantees (e.g., relaxing the auth or
secrets rules) require explicit human sign-off, not just an AI-drafted change.

**Versioning policy** (semantic versioning applied to this document):
- **MAJOR**: Backward-incompatible governance changes — removing a principle, or redefining one
  such that previously compliant work would no longer comply.
- **MINOR**: Adding a new principle or section, or materially expanding an existing principle's
  guidance.
- **PATCH**: Wording clarifications, typo fixes, and non-semantic refinements.

**Compliance review**: Every `/speckit-plan` and code review MUST verify alignment with this
constitution. Any deviation MUST be justified explicitly in the plan's complexity/deviation
tracking (or equivalent) rather than silently implemented. Repeated or unresolved deviations from
a given principle are grounds for revisiting that principle via amendment rather than tolerating
ongoing non-compliance.

**Version**: 1.0.0 | **Ratified**: 2026-08-20 | **Last Amended**: 2026-08-20
