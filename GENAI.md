# GenAI — Task Management API

This document answers the GenAI portion of the assessment. It covers how I used an AI assistant to generate a small RESTful API, how I checked the result, and what I had to fix or would still change.

The generated code lives in a separate scratch folder on my machine. It is **not** part of this repository, so this repo stays a single project as requested. The relevant excerpts are quoted below.

---

## 1. Tool and approach

- **Tool:** Claude (Anthropic), using the Code mode of the Claude desktop app, pointed at an empty local folder (`C:\GenAiTaskApi`).
- **Approach:** treat the AI as a fast junior-to-mid engineer, not as an oracle:
  1. Write one precise prompt that fixes the stack, the constraints and what "done" means.
  2. Let it generate the whole solution.
  3. Build and run the tests myself.
  4. Read the code that matters most: data access, authorization and validation.
  5. Ask for targeted corrections, then re-run the tests.

## 2. The prompt

```text
You are a senior .NET engineer. Generate a RESTful API for a simple task management system.

Stack: ASP.NET Core 10 Web API (controllers), C#, SQLite with plain ADO.NET
(Microsoft.Data.Sqlite) — do NOT use Entity Framework, Dapper or MediatR.

Domain:
- Task: Id (Guid), Title (required, max 100), Description (optional, max 1000),
  Status (enum: Todo, InProgress, Done), DueDate (DateOnly, optional), UserId (Guid).
- Assume a basic User model and JWT bearer authentication already exist; read the
  current user id from the "sub" claim.

Requirements:
- CRUD endpoints under /api/tasks: GET (list, newest due date first), GET {id},
  POST, PUT {id}, DELETE {id}. Use correct HTTP verbs and status codes
  (201 + Location on create, 204 on delete, 404 when not found).
- Users can only see and modify their own tasks; another user's task must return 404.
- Validate input and return RFC 7807 ProblemDetails for 400 errors.
- Follow Clean Architecture: Domain, Application (use cases + repository interface),
  Infrastructure (ADO.NET repository with parameterized SQL), Api (thin controllers).
- Include xUnit unit tests for the business rules and the use case.

Output: the file tree first, then each file's full content.
Briefly list any assumptions you made.
```

**Why it is written this way:**

| Prompt element | Reason |
|---|---|
| Role ("senior .NET engineer") | Pushes the output toward idiomatic, production-style code rather than a tutorial sample. |
| Exact stack and **forbidden** libraries | Without it, the default answer is EF Core. Naming what is *not* allowed prevents the most likely deviation. |
| Field-level constraints (max lengths, optional/required, enum values) | Gives the AI concrete rules to validate, and gives me concrete rules to verify. |
| "Assume auth exists; read `sub`" | Keeps the scope on the task API and avoids a half-built identity system. |
| "Another user's task must return 404" | States the authorization rule *and* the expected behaviour, so existence is not leaked through a 403. |
| Explicit status codes (201 + Location, 204, 404) and sort order | Removes ambiguity in the HTTP contract, so the output can be checked against a spec instead of against taste. |
| RFC 7807 | Pins the error contract instead of ad-hoc error bodies. |
| Layer responsibilities spelled out (use cases, repository interface, parameterized SQL) | Prevents the common shortcut of putting SQL or business rules in controllers. |
| "List any assumptions" | Brings hidden decisions out into the open so I can review them. |

## 3. Output samples

The AI produced a four-project solution (Domain / Application / Infrastructure / Api) plus unit and integration test projects. Representative excerpts:

**Domain: validation lives in the entity**

```csharp
public static TaskItem Create(Guid userId, string? title, string? description,
    TaskItemStatus status = TaskItemStatus.Todo, DateOnly? dueDate = null)
{
    var errors = new Dictionary<string, string[]>();
    if (userId == Guid.Empty)
        errors[nameof(UserId)] = ["A task must belong to a user."];

    var (normalizedTitle, normalizedDescription) = Validate(title, description, status, errors);
    ThrowIfAny(errors);   // throws DomainValidationException -> mapped to 400 ProblemDetails

    return new TaskItem(Guid.NewGuid(), userId, normalizedTitle!, normalizedDescription, status, dueDate);
}
```

It also named the entity `TaskItem` on its own, to avoid clashing with `System.Threading.Tasks.Task`.

**Infrastructure: ownership enforced in the SQL itself**

```csharp
command.CommandText = """
    UPDATE Tasks
    SET Title = $title, Description = $description, Status = $status, DueDate = $dueDate
    WHERE Id = $id AND UserId = $userId
    """;
AddTaskParameters(command, task);
return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
```

Every statement (`SELECT`, `UPDATE`, `DELETE`) filters by `UserId` and uses parameters, so even a bug in a higher layer cannot touch another user's row.

**Api: thin controller, 404 for foreign tasks**

```csharp
[ApiController]
[Route("api/tasks")]
[Authorize(Policy = AuthPolicies.HasUserId)]
public sealed class TasksController : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> GetById(
        Guid id, [FromServices] GetTaskUseCase useCase, CancellationToken cancellationToken)
    {
        var task = await useCase.ExecuteAsync(id, User.GetUserId(), cancellationToken);
        return task is null ? NotFound() : Ok(task);
    }
    // ...
}
```

The `HasUserId` policy rejects tokens whose `sub` is missing or not a valid Guid before any controller code runs.

## 4. How I validated the output

1. **Build:** `dotnet build` with no errors.
2. **Tests:** `dotnet test` gave **50 / 50 passing** (31 unit and 19 integration tests).
3. **Manual review**, file by file, focused on:
   - **SQL injection:** every query is parameterized. A test stores `x'); DROP TABLE Tasks; --` as a title and reads it back unchanged.
   - **Authorization:** every repository method takes `userId`, and every statement filters by it. Integration tests confirm user B gets 404 for user A's task on GET, PUT and DELETE.
   - **Validation:**
     - Blank, whitespace-only and over-length titles are rejected.
     - Descriptions over 1000 characters are rejected.
     - Undefined enum values for status are rejected.
     - All of these return `ValidationProblemDetails` in the same shape as model-binding errors.
   - **Defense in depth:** the database also has `CHECK` constraints on lengths and status.
4. **Log review:** the test run printed `HttpsRedirectionMiddleware: Failed to determine the https port`. This was a real finding (see below), not noise to ignore.

## 5. Corrections I made

| # | Issue found | Why it matters | Correction requested | Result |
|---|---|---|---|---|
| 1 | `Status` stored as an **integer** with `CHECK (Status IN (0,1,2))` | Reordering or inserting an enum member silently changes the meaning of existing rows. The data is also unreadable when inspecting the DB. | Store the enum **name** as TEXT and update the CHECK constraint and the mapping. | Done. Added tests asserting `typeof(Status) = 'text'` per value, and that the CHECK rejects an unknown value (`'Blocked'`). |
| 2 | `UseHttpsRedirection()` applied unconditionally | The in-memory test server has no HTTPS port, so every test run logged a warning. | Apply HTTPS redirection only outside the `Testing` environment. | Done. The warning is gone. |

After the corrections: **54 / 54 tests passing** (4 new tests for the TEXT status storage).

The AI also caught and fixed one of its own bugs during generation. Some 400 responses were not coming back as ProblemDetails; the integration tests it wrote exposed this and it corrected it. That is a good argument for always asking for tests: they caught a defect the generated code would otherwise have shipped with.

Both corrections went through the AI, but I identified them myself and then verified them, both by reading the diff and with a full test run.

## 6. Edge cases, authentication and validation: what was covered and what was missing

**Covered well by the AI:**

- Ownership checks on every operation, plus 404 (not 403) for other users' tasks, so task existence is not leaked.
- A missing token returns 401. A token without a valid Guid `sub` is rejected by the authorization policy.
- Trimming input, with whitespace-only descriptions normalized to `null`.
- `PUT` with full-replacement semantics.
- An update or delete that affects 0 rows returns 404, which also covers a task deleted concurrently.
- Stable ordering with tie-breakers (`Title`, `Id`).
- `CHECK` constraints mirroring the domain rules.

**Missing or questionable, and what I would do:**

| Gap | Impact | What I would do |
|---|---|---|
| **No pagination** on `GET /api/tasks` | Unbounded result sets once a user has many tasks. | Add `page`/`pageSize` (with a max) or keyset pagination on `(DueDate, Id)`. |
| **Exceptions for expected validation failures** | Validation errors are normal outcomes, not exceptional ones. Exceptions make control flow implicit and cost more. | Return a `Result`/`OperationResult<T>` from the domain and application layers, which is what I did in the main ExpenseTracker project. |
| `ORDER BY DueDate IS NULL, DueDate DESC, ...` | The leading expression prevents SQLite from fully using `IX_Tasks_UserId_DueDate` for the sort. | Fine at this scale. For larger data, split into two indexed queries or store a sortable sentinel. |
| Status values are still listed in the `CHECK` constraint | Adding a new status needs a schema change (now explicit rather than silent). | Acceptable. Pair it with a real migration strategy, which this sample does not have (schema is `CREATE IF NOT EXISTS`). |
| **No DueDate rule** | Past due dates are accepted. My prompt did not specify a rule, so the AI did not invent one. | Clarify with the product owner. For tasks, overdue dates are usually valid, unlike the expense dates in my project. |
| Connection string resolved eagerly at registration | Integration tests have to remove and re-register services to swap the database. | Resolve it lazily from `IConfiguration`/options, as in ExpenseTracker. |
| **Scope creep** | It added 19 integration tests I did not ask for. They were useful, but it did not ask first. | Expected AI behaviour, worth controlling: state the scope explicitly, and always review *everything* it adds. |

## 7. How GenAI was used in the main ExpenseTracker project

To be transparent: I also used Claude as a pair programmer for the main ExpenseTracker solution in this repository. The way we worked:

- **I set the architecture and constraints:**
  - Clean Architecture.
  - Plain ADO.NET, with no EF, Dapper or MediatR.
  - A `Result` pattern instead of exceptions.
  - PBKDF2 hashing, JWT, Angular standalone components with signals.
- **We worked in small TDD increments.** Each step produced the tests first, then the implementation. The commit history shows the separate `test:` and `feat:` commits.
- **I ran everything myself:** every build, test run and commit happened on my machine. I reviewed each change before committing, and I rejected or adjusted suggestions that did not fit. One example is pinning `Microsoft.Bcl.Cryptography` to fix a NuGet vulnerability warning (NU1903) instead of ignoring it.
- **I own the result:** the AI sped up typing and helped me catch edge cases. The design decisions, the trade-offs documented in the README, and the responsibility for correctness are mine.

**My takeaway:** GenAI is most valuable when the prompt makes the constraints explicit, the output comes with tests, and a human reviews the critical paths: SQL, authorization and validation. It does not replace that review. In this exercise the review found two real issues that the passing test suite did not flag.
