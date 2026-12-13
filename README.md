# Expense Tracker

## User Story
As a registered user, I want to record my expenses (description, amount, category and date)
so that I can track where my money goes each month.

## Design Decisions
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

<!-- Pending sections: Architecture, Tech Stack, Setup, Demo Credentials, Testing (TDD), Trade-offs & Next Steps -->
