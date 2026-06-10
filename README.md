# Task Manager

A small to-do task management app: **ASP.NET Core (.NET 10) API** + **React 19 / TypeScript frontend**, with SQLite persistence via EF Core.

Built as a take-home exercise. Beyond CRUD it includes the features I consider table stakes for a production MVP: validation on both sides, RFC 9457 error responses, pagination/filtering/search/sorting, optimistic UI updates, rate limiting, health checks, OpenAPI docs, seed data, tests on both sides, and CI.

---

## Quick start

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), Node 20+.

**Terminal 1 — API** (http://localhost:5050):

```bash
cd backend
dotnet run --project TodoApi
```

First run applies EF migrations and seeds sample data automatically (dev only). Interactive API docs: http://localhost:5050/scalar/v1

**Terminal 2 — frontend** (http://localhost:5173):

```bash
cd frontend
npm install
npm run dev
```

The Vite dev server proxies `/api` to the backend, so this is all you need.

**Tests** — 26 backend (unit + integration), 11 frontend:

```bash
cd backend && dotnet test
cd frontend && npm test
```

---

## Architecture

```mermaid
flowchart LR
    subgraph frontend [React frontend]
        UI[Components] --> TQ[TanStack Query hooks] --> AC[Typed API client]
    end
    subgraph backend [ASP.NET Core API]
        MW[Middleware: exception handler, CORS, rate limiter] --> C[TodosController]
        C --> S[TodoService] --> EF[(EF Core + SQLite)]
    end
    AC -- "JSON over HTTP (problem+json on errors)" --> MW
```

**Backend layering** — each layer has one job:

| Layer | Responsibility |
|---|---|
| `Controllers/` | HTTP translation only: bind/validate input, map service results to status codes |
| `Services/` | Business rules (e.g. `CompletedAt` stamping on status transitions), query composition |
| `Data/` | `DbContext`, schema configuration, central audit stamping, migrations, dev seeder |
| `Contracts/` | Request/response DTOs — entities never cross the API boundary |
| `Models/` | EF Core entities and enums |

**Frontend structure** — server state and UI state are kept apart:

| Folder | Responsibility |
|---|---|
| `src/api/` | Typed fetch client; translates problem+json into `ApiError` with normalized field errors |
| `src/hooks/` | TanStack Query hooks: caching, invalidation, optimistic status toggle with rollback |
| `src/components/` | Presentational components receiving data + callbacks |
| `src/App.tsx` | Composition root: filter/sort/page state, wiring hooks to components |

## API

Base path `/api/todos`. Errors are RFC 9457 `application/problem+json`; validation failures return the standard ASP.NET `errors` dictionary.

| Method | Route | Notes |
|---|---|---|
| GET | `/api/todos` | `status`, `search`, `sortBy` (createdAt/dueDate/priority/title), `sortDir`, `page`, `pageSize` (≤100). Returns `{ items, page, pageSize, totalCount, totalPages }` |
| GET | `/api/todos/{id}` | 404 if missing |
| POST | `/api/todos` | 201 + `Location` header |
| PUT | `/api/todos/{id}` | Full replacement; 200 with updated body |
| DELETE | `/api/todos/{id}` | 204; 404 if missing |
| GET | `/health` | Liveness + DbContext connectivity |

A runnable request collection lives in [`backend/TodoApi/TodoApi.http`](backend/TodoApi/TodoApi.http).

---

## Key decisions and trade-offs

1. **SQLite file database for the app, in-memory SQLite for tests.** The brief offered "SQLite or EF Core in-memory" — I used each where it's strongest. A file database exercises real migrations and survives restarts with zero infrastructure for reviewers; tests swap in `Data Source=:memory:` so they still run against a real SQL engine (the EF InMemory provider skips SQL translation and can green-light queries that would fail in production).

2. **Controllers rather than minimal APIs.** Both are current; I chose controllers because `[ApiController]` gives automatic model validation → 400 `ValidationProblemDetails` with zero plumbing, and the conventions make the HTTP surface easy to scan. For a service this size minimal APIs with route groups would also be fine — it's a style choice, not an architecture one.

3. **A service layer, but no repository wrapper over EF Core.** `DbContext` already implements the repository and unit-of-work patterns; wrapping it adds indirection without testability gains (tests use real SQLite instead of mocks). The service layer earns its place by holding business rules — `CompletedAt` transition stamping — and keeping controllers thin.

4. **DTOs with manual mapping, no AutoMapper.** One aggregate, nine fields: explicit mapping is compile-time checked, trivially debuggable, and free of dependency/configuration cost. I'd reconsider at ~5+ aggregates with deep graphs.

5. **`Status` stored as a string, `Priority` stored as an int.** Deliberately inconsistent: status is human-readable in the database and only ever filtered by equality, while priority participates in `ORDER BY` — alphabetical ordering of `"High" < "Low" < "Medium"` would be wrong. A unit test pins the semantic ordering.

6. **Version 7 GUIDs for ids.** Time-ordered (index-friendly inserts) without leaking row counts the way sequential integers do.

7. **No authentication — the biggest deliberate omission.** Single-user scope keeps the exercise focused. The intended production design: OIDC provider issuing JWTs, `[Authorize]` + bearer validation, an `OwnerId` column with an EF global query filter for tenant isolation, and per-user rate limit partitions. Auth bolted onto a take-home tends to be security theater; I'd rather show the design than a hardcoded credential check.

8. **Optimistic UI for the status toggle only.** Toggling is the highest-frequency action and benefits most from instant feedback; the cache is patched immediately, rolled back on failure, and reconciled with the server afterwards. Create/edit/delete just invalidate — they're rarer, and the simpler path has fewer failure modes.

9. **Dev-only auto-migrate and seed at startup.** Great demo ergonomics; wrong for production, where N instances would race — migrations belong in the deploy pipeline with an explicit rollback point. The code path is environment-gated and commented to that effect.

10. **Hand-written CSS, no component library.** ~350 lines of plain CSS with custom properties covers this UI. A design system (or Tailwind) earns its complexity at team scale, not here.

11. **PUT with full-replacement semantics, no PATCH.** One unambiguous update contract; the form always has the full object. JSON Patch/merge-patch adds spec surface this app doesn't need yet.

12. **Search via case-normalized `LIKE`.** Not index-friendly — acceptable at this scale, and the production answer (SQLite FTS5 / Postgres `tsvector`) is a storage-level change behind the same service method.

## Assumptions

- **Single user, trusted client** — no auth/tenancy yet (see decision 7).
- **Due dates are calendar dates** (`DateOnly`), not instants: "due June 15" means June 15 wherever you are. Timestamps (`createdAt`, `completedAt`) are UTC; the client renders them in local time.
- **Modest data volume** — SQLite's single-writer model and offset pagination are fine; both have documented upgrade paths.
- **Deleting is idempotent-ish but honest**: a second DELETE returns 404 rather than 204, telling the client the resource was already gone.
- Past due dates are allowed on create/update (logging overdue work is legitimate).

## What I'd build next for production

Roughly in order:

1. **AuthN/AuthZ** — OIDC + JWT bearer; `OwnerId` FK + global query filter (see decision 7).
2. **Postgres** — provider swap + connection string; migrations move into the deploy step. SQLite's single writer is the first real bottleneck.
3. **Optimistic concurrency** — a version column checked on update (`409 Conflict` + `If-Match`/ETags) so two tabs can't silently clobber each other. The UpdatedAt column and TanStack's rollback machinery make the client side straightforward.
4. **Containerization & deploy** — Dockerfiles + compose for parity; health endpoint wired to orchestrator probes.
5. **Observability** — OpenTelemetry traces/metrics + structured log shipping; the `traceId` already present in problem+json responses becomes actually clickable.
6. **Soft delete with undo** rather than hard delete; audit history if requirements grow.
7. **E2E tests** (Playwright) covering the critical create→toggle→delete journey.
8. **Frontend growth** — URL-synced filter state (deep links), route-level code splitting, i18n, dark mode.

## Repository layout

```
backend/
  TodoApp.sln
  TodoApi/            ASP.NET Core Web API (see layering table above)
  TodoApi.Tests/      xUnit: Unit/ (service on in-memory SQLite)
                      + Integration/ (WebApplicationFactory over the real pipeline)
frontend/
  src/                React 19 + TypeScript (see structure table above)
  src/test/           Vitest + Testing Library
.github/workflows/    CI: build + test both projects
```
