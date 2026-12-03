# Stories

Each story is one session, one approved plan and one commit. It must be testable on its own: when it is done, `dotnet build` has no warnings and `dotnet test` is green.

Design: one API project (`src/TaskManagement.Api`) and one test project (`tests/TaskManagement.Api.Tests`). Nothing else.

## Decisions (from the P0.2 interview)

| Area | Decision |
|---|---|
| Auth | `POST /api/auth/login` with email and password against seeded users; returns a JWT. No registration. |
| User | `Id` (int), `Email`, `PasswordHash`, hashed with `PasswordHasher<T>`. |
| Status | `Todo`, `InProgress`, `Done`, as strings in JSON. Any transition is allowed. |
| Validation | `title` required, ≤200 · `description` optional, ≤1000 · `dueDate` optional, not in the past on create, or on update when it changes. Compared by day with an injected `TimeProvider`. |
| Persistence | SQLite, `EnsureCreated` on startup, users seeded with `HasData`, `int` ids. Tests use in-memory SQLite. |
| JSON | ASP.NET Core defaults: camelCase (`dueDate`). `dueDate` is a date without time (`DateOnly`). |

---

## E0 Setup

### S0.1 Solution and `CLAUDE.md`

- [ ] `TaskManagement.slnx` with `src/TaskManagement.Api` (.NET 10, controllers) and `tests/TaskManagement.Api.Tests` (xUnit v3).
- [ ] Nullable enabled and warnings treated as errors in both projects.
- [ ] `dotnet build` passes with no warnings.
- [ ] `dotnet test` runs and passes (one smoke test).
- [ ] `CLAUDE.md` with commands, team style, scope rules and workflow.

---

## E1 Tasks: domain and data

### S1.1 `TaskItem` entity

As a user, I want my tasks to always hold valid data.

- [ ] A task has `Id`, `Title`, `Description`, `Status`, `DueDate` and `UserId`.
- [ ] `Title` is required (not empty or whitespace) and at most 200 characters.
- [ ] `Description` is optional and at most 1000 characters.
- [ ] `Status` is `Todo` when not given, and must be one of `Todo`, `InProgress`, `Done`.
- [ ] `DueDate` is optional. On create it cannot be before today.
- [ ] On update, a past `DueDate` is accepted only if it did not change, so an overdue task can still be edited.
- [ ] "Today" comes from `TimeProvider`, so tests control the date.
- [ ] Each violation reports the field and a message.

Tests: unit tests on the entity, one per rule.

### S1.2 Persistence and seeded users

As a developer, I want tasks and users stored in SQLite so that data survives restarts.

- [ ] `DbContext` with `Users` and `Tasks`.
- [ ] `TaskItem.UserId` is a required foreign key to `User`.
- [ ] Column limits match the entity rules (200 and 1000); `Status` is stored as text.
- [ ] The database is created on startup with `EnsureCreated`.
- [ ] Two users are seeded with `HasData`: `alice@example.com` and `bob@example.com`, both with password `Passw0rd!` (demo only), stored hashed.

Tests: a task saved and read back keeps all its fields; both seeded users exist.

---

## E2 Security

### S2.1 Login and JWT

As a user, I want to sign in and get a token so that I can call the tasks API.

- [ ] `POST /api/auth/login` with `{ email, password }` returns 200 with a JWT.
- [ ] The token carries the user id in the `sub` claim and expires after 1 hour.
- [ ] A wrong password or an unknown email returns the same 401, so the response does not reveal which emails exist.
- [ ] An empty email or password returns 400.
- [ ] The signing key is read from configuration (user-secrets in development, set by the test host in tests). It is never in source code or `appsettings.json`. Startup fails if it is missing.

Tests: integration tests for valid login, wrong password, unknown email and empty body.

---

## E3 Tasks API

All endpoints require a valid token. The owner is always the user in the token: the body never carries `userId` or `id`. Responses are DTOs, never entities.

### S3.1 Create and get a task

As a user, I want to create a task and read it back.

- [ ] `POST /api/tasks` returns 201, a `Location` header pointing to the new task, and the task in the body.
- [ ] The new task belongs to the user in the token.
- [ ] `GET /api/tasks/{id}` returns 200 with the task.
- [ ] A task that does not exist returns 404.
- [ ] Another user's task returns 404, not 403, so its existence is not revealed.
- [ ] Invalid input returns 400 ValidationProblemDetails with errors per field.
- [ ] No token returns 401.

Tests: create + get, 400 per field, 404, another user's task → 404, no token → 401.

### S3.2 List my tasks

As a user, I want to see all my tasks.

- [ ] `GET /api/tasks` returns 200 with only the caller's tasks.
- [ ] An empty list returns 200 with `[]`.

Tests: Alice and Bob each create tasks; each one only sees their own.

### S3.3 Update a task

As a user, I want to change a task's title, description, status or due date.

- [ ] `PUT /api/tasks/{id}` replaces `title`, `description`, `status` and `dueDate` and returns 204.
- [ ] The entity rules apply (including the "past due date only if unchanged" rule); violations return 400 per field.
- [ ] A missing task or another user's task returns 404, and the task is not changed.

Tests: update + get, 400, another user's task → 404 and unchanged.

### S3.4 Delete a task

As a user, I want to delete a task I no longer need.

- [ ] `DELETE /api/tasks/{id}` returns 204; a later `GET` returns 404.
- [ ] A missing task or another user's task returns 404, and the task is not deleted.

Tests: delete + get → 404, another user's task → 404 and still exists.

---

## E4 Delivery

### S4.1 Consistent errors and edge cases

As an API client, I want every error in the same format.

- [ ] Every 4xx and 5xx body is ProblemDetails (`application/problem+json`), including 401 and 404.
- [ ] Malformed JSON returns 400.
- [ ] An unknown `status` string (for example `"Finished"`) returns 400 with an error on `status`.
- [ ] An unhandled exception returns 500 ProblemDetails with no stack trace.

Tests: malformed JSON, unknown status, 404 body is ProblemDetails.

### S4.2 Documentation

- [ ] README: features, how to run, seeded users, example requests and how to run the tests.
- [ ] `docs/prompts/` holds every prompt used, in order.
