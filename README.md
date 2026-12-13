# Expense Tracker

A small full-stack expense tracker built for the Ballast Lane .NET technical exercise:
an **ASP.NET Core (.NET 10) Web API** following **Clean Architecture**, developed with **TDD**,
persisted with **plain ADO.NET over SQLite** (no Entity Framework, Dapper or MediatR), secured
with **JWT**, and consumed by an **Angular** frontend.

> The GenAI part of the exercise is answered in [`GENAI.md`](GENAI.md).

## Contents
- [User story](#user-story)
- [Quick start](#quick-start)
- [Architecture](#architecture)
- [API](#api)
- [Testing and TDD](#testing-and-tdd)
- [Design decisions](#design-decisions)
- [Trade-offs and next steps](#trade-offs-and-next-steps)

## User story
> **As a** registered user,
> **I want to** record my expenses (description, amount, category and date),
> **so that** I can track where my money goes each month.

**Acceptance criteria**
- I can sign up, log in and log out; my expenses are only visible to me.
- I can create, list, edit and delete expenses.
- An expense needs a description (max 200 characters), an amount greater than zero, a valid
  category and a date that is not in the future.
- I can filter my expenses by category and see the total of what is listed.

## Quick start

**Prerequisites:** [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) and
[Node.js 22+](https://nodejs.org/) with npm.

```bash
# 1) API  ->  http://localhost:5145
cd src/ExpenseTracker.Api
dotnet run

# 2) Frontend (in a second terminal)  ->  http://localhost:4200
cd frontend
npm install
npm start
```

Open <http://localhost:4200> and log in with the seeded demo account:

| Email | Password |
| --- | --- |
| `demo@expensetracker.dev` | `Demo1234` |

On first run the API creates `expensetracker.db` (SQLite) and seeds the demo user with six
sample expenses. Delete that file to start from scratch. You can also sign up with a new account.

`src/ExpenseTracker.Api/ExpenseTracker.Api.http` contains ready-to-run requests for every
endpoint (Visual Studio / VS Code REST Client).

## Architecture

```mermaid
flowchart LR
    UI["Angular SPA<br/>(frontend/)"] -->|HTTP + JWT| API
    subgraph Backend
        API["Api<br/>controllers, auth, composition root"] --> APP["Application<br/>use cases, ports, DTOs"]
        INF["Infrastructure<br/>ADO.NET repositories, PBKDF2, JWT"] --> APP
        APP --> DOM["Domain<br/>entities and business rules"]
    end
    INF --> DB[("SQLite")]
```

Dependencies point inwards and are enforced by project references: **Domain** depends on
nothing, **Application** only on Domain, and **Infrastructure** implements the interfaces
(ports) that Application defines. **Api** is the only project that knows every layer.

| Project | Responsibility |
| --- | --- |
| `ExpenseTracker.Domain` | `Expense` and `User` entities with all business rules and validation. |
| `ExpenseTracker.Application` | Use cases (`ExpenseService`, `AuthService`), password policy, ownership rules and the ports (`IExpenseRepository`, `IUserRepository`, `IPasswordHasher`, `ITokenService`, `IClock`). |
| `ExpenseTracker.Infrastructure` | Data access layer with ADO.NET + SQLite, PBKDF2 password hashing, JWT generation, system clock. |
| `ExpenseTracker.Api` | REST controllers, JWT bearer authentication, ProblemDetails error mapping, DI wiring, demo data seeding. |
| `frontend/` | Angular 22 SPA: login/sign-up, expense list with filter and totals, create/edit/delete. |

```
├── src/
│   ├── ExpenseTracker.Domain/
│   ├── ExpenseTracker.Application/
│   ├── ExpenseTracker.Infrastructure/
│   └── ExpenseTracker.Api/
├── tests/
│   ├── ExpenseTracker.Domain.Tests/
│   ├── ExpenseTracker.Application.Tests/
│   ├── ExpenseTracker.Infrastructure.Tests/
│   └── ExpenseTracker.Api.Tests/
├── frontend/
├── README.md
└── GENAI.md
```

## API

All responses are JSON. Errors use RFC 7807 `ProblemDetails`.

**Users API** (`/api/auth`)

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Anonymous | Create a user. `201` · `400` weak password/invalid email · `409` email taken |
| `POST` | `/api/auth/login` | Anonymous | Returns a JWT. `200` · `401` invalid credentials |
| `GET` | `/api/auth/me` | **Bearer token** | Current user. `200` · `401` |
| `GET` | `/api/auth/public` | Anonymous | Public endpoint (non-authorized example). `200` |

**Expenses API** (`/api/expenses`, all routes require a bearer token)

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/expenses` | List my expenses, newest first. `200` |
| `GET` | `/api/expenses/{id}` | Get one. `200` · `404` |
| `POST` | `/api/expenses` | Create. `201` + `Location` · `400` |
| `PUT` | `/api/expenses/{id}` | Update. `200` · `400` · `404` |
| `DELETE` | `/api/expenses/{id}` | Delete. `204` · `404` |

Example request body:

```json
{ "description": "Lunch", "amount": 150.50, "category": "Food", "date": "2026-12-12" }
```

Categories: `Food`, `Transport`, `Housing`, `Entertainment`, `Health`, `Other`.
Accessing another user's expense returns `404`, so its existence is never revealed.

## Testing and TDD

```bash
# Backend: 71 tests (domain, application, infrastructure, API)
dotnet test

# Frontend: 15 tests (Vitest)
cd frontend
npx ng test --watch=false
```

| Suite | What it covers | Approach |
| --- | --- | --- |
| `Domain.Tests` | Every business rule of `Expense` and `User` | Pure unit tests |
| `Application.Tests` | Use cases, ownership, password policy, login without account enumeration | Unit tests with NSubstitute fakes |
| `Infrastructure.Tests` | SQL in every repository, PBKDF2 hashing, JWT claims/expiry/signature | Real in-memory SQLite per test, fixed clock |
| `Api.Tests` | Status codes, auth/authorization, full CRUD flow, cross-user isolation | `WebApplicationFactory` running the real pipeline |
| Frontend specs | Auth service, interceptor, form validation, list/filter/total, delete confirmation | Angular TestBed + `HttpTestingController` |

**TDD workflow.** The backend was built in red-green cycles, and the commit history shows it:
each `test:` commit adds failing tests and the following `feat:` commit makes them pass
(`git log --oneline`). Tests drove the design. For example, injecting `IClock` and
`TimeProvider` came from needing deterministic date and expiry rules, and the cross-user
`404` behavior was specified as a test before any controller existed.

## Design decisions

### Domain
- **Domain rules live in the entity.** `Expense.Create` and `Expense.Update` validate every
  business rule and return a `Result<T>` instead of throwing, so the API can map failures to
  400 responses without exception-driven flow.
- **`today` is injected, not read from the clock.** This keeps the "date cannot be in the
  future" rule deterministic and testable.
- **`Update` is all-or-nothing.** If validation fails, no field changes, so the entity is
  never left half-updated.
- **`Rehydrate` for persistence.** The data layer rebuilds stored records without
  re-validating them, so tightening a rule later doesn't break reading existing data.
- **The domain never sees plain-text passwords.** `User` only stores a password hash; the
  password-strength policy is enforced in the Application layer right before hashing, so a raw
  password can't leak into the domain model or the database.
- **Emails are normalized** (trimmed, lower-cased) at creation, so uniqueness checks and login
  are case-insensitive by construction.

### Application
- **Ownership is enforced in the Application layer.** Every expense operation is scoped to the
  authenticated user. An expense that belongs to someone else is reported as *not found*
  (404, not 403) so its existence is never revealed.
- **`OperationResult<T>` carries an `ErrorType`** (Validation, NotFound, Conflict,
  Unauthorized). Use cases stay HTTP-agnostic; the API maps each error type to a status code
  in one place.
- **`IClock` abstraction.** The current date comes from an injected clock, so services and
  tests never depend on the real system time.
- **No account enumeration on login.** An unknown email and a wrong password return the exact
  same `401` message, so the API never reveals which emails are registered.
- **Hashing and token generation are behind interfaces** (`IPasswordHasher`, `ITokenService`).
  The Application layer defines *what* it needs; Infrastructure decides *how* (PBKDF2, JWT), and
  tests replace both with substitutes.

### Infrastructure
- **Plain ADO.NET over SQLite (no EF, Dapper or MediatR), as required.** Every query is
  parameterized (no string concatenation), connections are opened per operation and disposed
  with `await using`, and mapping is explicit in each repository.
- **Exact storage for money and dates.** SQLite has no decimal, date or GUID types, so amounts,
  dates (`yyyy-MM-dd`) and IDs are stored as invariant-culture TEXT. This avoids
  floating-point rounding on money, and ISO dates still sort correctly in `ORDER BY`.
- **The database enforces integrity too.** `Email` is `UNIQUE` (a safety net behind the
  service-level check) and `Expenses.UserId` is a foreign key with `ON DELETE CASCADE`.
  An index on `(UserId, Date DESC)` backs the most common query: a user's expenses, newest first.
- **Repository tests hit a real database.** Infrastructure tests run against an isolated
  in-memory SQLite instance per test (no mocks), because what they verify is the SQL itself.
- **Password hashing with PBKDF2-HMAC-SHA256 from the base library** (600,000 iterations,
  random 16-byte salt, constant-time comparison). ASP.NET Core Identity was not used because it
  depends on Entity Framework. The algorithm and iteration count are stored with each hash, so
  the cost can be increased later without invalidating existing passwords.
- **Stateless JWT authentication** (HMAC-SHA256, `sub`/`email`/`jti` claims, configurable
  expiration). The token service receives a `TimeProvider`, so expiration is unit-tested with
  a fixed clock.

### API
- **Thin controllers.** Controllers only translate HTTP to use cases and back. A single
  extension maps each `ErrorType` to an RFC 7807 `ProblemDetails` response (400/401/404/409).
- **One composition root.** All wiring lives in `ServiceCollectionExtensions`, the only class
  that knows every layer. Settings are read lazily so integration tests can swap the database
  and JWT configuration without touching production code.
- **Fail fast on bad configuration.** JWT options are validated on startup (issuer, audience,
  key of at least 32 bytes). Only `appsettings.Development.json` contains a signing key, so a
  production deployment refuses to start until a real key is provided (e.g. via the
  `Jwt__SigningKey` environment variable).
- **API tests run the real pipeline.** `WebApplicationFactory` boots the actual API (routing,
  JWT authentication, controllers, services and SQL) against an isolated in-memory database, so
  endpoint tests verify status codes, authorization and cross-user isolation end to end.

### Frontend
- **Frontend: Angular with standalone components, signals and the new control flow.** State
  lives in signals (`computed` for the filtered list and totals), with no extra state library.
  Lazy-loaded routes are protected by functional guards, and a functional HTTP interceptor
  attaches the JWT and logs the user out on `401`.
- **Client validation mirrors the API rules** (required description, positive amount, no future
  dates) for instant feedback, but the API stays the source of truth: its `ProblemDetails`
  messages are shown to the user as-is.
- **Dev proxy instead of hard-coded URLs.** The Angular dev server proxies `/api` to the
  backend, so the frontend only uses relative URLs and no environment-specific configuration.

## Trade-offs and next steps
- **SQLite** keeps setup at zero for reviewers. For production I would move to SQL Server or
  PostgreSQL behind the same repository interfaces, with versioned migration scripts instead
  of the `CREATE TABLE IF NOT EXISTS` initializer.
- **Token storage.** The JWT is kept in `localStorage` for simplicity. A production setup
  would prefer short-lived access tokens with refresh tokens in `HttpOnly` cookies to reduce
  XSS exposure.
- **Login hardening.** I would add rate limiting / lockout on `/api/auth/login` (ASP.NET Core
  rate limiting middleware).
- **Scale features.** I would add pagination and date-range filters on `GET /api/expenses`
  (the `(UserId, Date)` index already supports them) and server-side monthly summaries.
- **Delivery.** A CI pipeline (GitHub Actions) running both test suites, a Dockerfile, and
  OpenAPI UI in development.
