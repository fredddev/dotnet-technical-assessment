# TaskManagement API – Generative AI Exercise

A REST API for managing tasks, built with **Claude Code** as the generative AI tool. This README explains, first, **how I used AI to build it from scratch**, and then, at the end, what the API does and how to run it ([About the project](#about-the-project)).

---

## How I used AI to build it

### Where the prompts are

Every prompt I used is in [`docs/prompts/`](docs/prompts/), one file per prompt, named `P<epic>.<n>-<what-the-prompt-does>.md` so they sort in the order I sent them (for example [`P0.1-generate-claude-md.md`](docs/prompts/P0.1-generate-claude-md.md)). Each file has:

- **Story:** the story the prompt belongs to,
- **Prompt:** the prompt as I wrote it,
- **Technique:** the practice it applies (project memory, plan mode, TDD…),
- **Claude's response:** what Claude produced,
- **My decision:** what I accepted, changed or rejected, and why.

The project's standing instructions (the "permanent prompts") are in [`CLAUDE.md`](CLAUDE.md), [`.claude/commands/story.md`](.claude/commands/story.md) and [`.claude/agents/code-reviewer.md`](.claude/agents/code-reviewer.md). The stories they refer to are in [`docs/STORIES.md`](docs/STORIES.md).

### Structure

```
genai/TaskManagement/
├── README.md                    this file
├── CLAUDE.md                    project memory: commands, team style, limits
├── Directory.Build.props        shared build settings: .NET 10, nullable, warnings as errors
├── TaskManagement.slnx
├── .claude/
│   ├── settings.json            permissions: build and tests allowed, git commit and push denied
│   ├── commands/story.md        /story <id>: the standard workflow for one story
│   └── agents/code-reviewer.md  independent reviewer, with no prior context
├── docs/
│   ├── EXERCISE.md              the exercise statement
│   ├── STORIES.md               epics and stories with acceptance criteria
│   └── prompts/                 every prompt used, one file per prompt
├── src/TaskManagement.Api/
│   ├── Auth/                    login, JWT issuing, options
│   ├── Data/                    DbContext and seeded users
│   ├── Tasks/                   entity, rules, DTOs, service, controller
│   └── Users/                   User entity
└── tests/TaskManagement.Api.Tests/
    ├── Tasks/                   entity unit tests and tasks API tests
    ├── Auth/                    login tests and the test host
    ├── Data/                    persistence tests
    └── ErrorResponseTests.cs    ProblemDetails for every error
```

### Principles (good practices)

1. **Explore → Plan → Implement → Verify → Commit.** Claude does not write code until I approve a plan (Plan Mode). The commit is mine.
2. **Tests are the verification.** TDD: first the failing test, then the minimum code to make it pass.
3. **Focused context.** One story per session, with `/clear` between stories.
4. **A short `CLAUDE.md`**, containing only what Claude cannot work out from the code.
5. **Correct course early** (`Esc` to stop, `Esc Esc` to go back).
6. **Review by a different agent**, without the context of whoever wrote the code.
7. **The human decides** what gets accepted.

### 1. Set up the tool before generating code

**`CLAUDE.md`**: the project memory that Claude Code loads in every session. It contains:

- **Commands** for build, tests and run, so Claude can verify its own work.
- **Team style:** thin controllers, DTOs as `record`, manual mapping, `CancellationToken` on every async method, ProblemDetails for errors, and tests named `Method_Scenario_Expected`.
- **Scope rules:** only what the current story asks for; no new projects, interfaces or packages without asking.
- **Workflow:** TDD; changing a test to make it pass is forbidden; one commit per story, made by me.

**`.claude/settings.json`**: Claude can build and run tests without asking for permission, but it cannot run `git commit` or `git push`. Those are reserved for the human.

**`/story <id>`**: a command that always repeats the same workflow: read the story → plan → failing test → minimal implementation → summary, without committing.

### 2. Divide and conquer: epics → stories

Each story is one session, one approved plan and one commit, so every diff can be reviewed in minutes.

| Epic | Story | Acceptance criteria (summary) |
|---|---|---|
| E0 Setup | S0.1 Solution and `CLAUDE.md` | Builds with no warnings; `dotnet test` runs |
| E1 Tasks: domain and data | S1.1 `TaskItem` entity | `title` required (≤200); `description` ≤1000; valid `status`; `dueDate` not in the past |
| | S1.2 Persistence and seeded users | EF Core + SQLite; FK to `User`; two seeded users with hashed passwords |
| E2 Security | S2.1 Login and JWT | Token with the user id, 1 hour; same 401 for wrong password and unknown email; key never in code |
| E3 Tasks API | S3.1 Create and get | 201 + `Location`; another user's task → 404; no token → 401 |
| | S3.2 List my tasks | Only the caller's tasks; `[]` when empty |
| | S3.3 Update | 204; entity rules apply; another user's task → 404 and unchanged |
| | S3.4 Delete | 204, then 404; another user's task → 404 and not deleted |
| E4 Delivery | S4.1 Consistent errors | Every error is ProblemDetails; unknown `status` → 400 on `status`; 500 without stack trace |
| | S4.2 Documentation | README and `docs/prompts/` |

Data ownership is not a story of its own: "another user's task → 404" is an acceptance criterion of every endpoint story, so no endpoint was ever written without the check.

### 3. Tests, without overdoing it

**65 tests:** 17 unit tests on the entity (pure rules), 3 persistence tests on in-memory SQLite, and integration tests with `WebApplicationFactory` for endpoints, authentication, data ownership and error responses, which is where AI tends to fail. The goal is not 100% coverage, but that **every rule has a test that fails if the rule breaks**. To check this, I broke a rule on purpose and confirmed that its test failed.

### 4. Avoiding over-engineering

- Explicit rules in `CLAUDE.md` that forbid unnecessary patterns by name.
- Plan Mode: rejecting a file in the plan is cheaper than deleting it from the diff.
- "The minimum code that makes the test pass": anything without a test is not requested.
- Claude asks instead of inventing requirements.
- During review: "What in this diff can be deleted without breaking any test?"

### 5. Code review with a context-free agent

The agent that writes the code has its own justifications in context, so the review is done by the `code-reviewer` subagent. It only sees the diff, `CLAUDE.md` and the story, and reports bugs, missing tests, over-engineering and style deviations. For the security stories (S2.1 and S2.2) I also used a new, completely separate Claude Code session.

I classify each finding myself: **apply**, **reject (with a reason)** or **pending**. The reviewer can be wrong too.

### 6. Prompt engineering techniques

The classic techniques are in the project, applied through Claude Code's own features instead of written into each prompt:

| Technique | Where it is applied |
|---|---|
| **Role prompting** | The [`code-reviewer`](.claude/agents/code-reviewer.md) agent has a specific role: an independent reviewer who did not write the code and judges only the diff, `CLAUDE.md` and the story. |
| **Chain of thought** | Plan Mode and [`/story`](.claude/commands/story.md): Claude reasons through the change and writes a plan before any code, and I approve it. The reasoning is written down, so I can review it and correct it. |
| **Semantic filtering** (constraining the output) | The *Scope* rules in [`CLAUDE.md`](CLAUDE.md) forbid unnecessary patterns by name (MediatR, AutoMapper, repositories over EF Core…). The reviewer must use a fixed report format and report only findings it can point to in the code. |

What I chose not to do:

- **No generic role** such as "You are a senior .NET developer". Concrete rules in `CLAUDE.md` (style, scope, workflow) guide the model better than a vague role.
- **No "think step by step" in the prompts.** Plan Mode replaces it and leaves the reasoning in a plan I can review before any code is written.

---

## Validation, corrections and edge cases

### How I validated the AI's suggestions

- I reviewed the plan before any code was written.
- Green tests and a build with no warnings are the definition of "done".
- I read the full diff of every story.
- An independent agent reviewed every story.
- I tested the API by hand: login → token → CRUD → trying to access another user's task.

---

## About the project

Each user signs in, gets a JWT and manages **only their own** tasks: create, read, list, update and delete.

### Features

- **Login with JWT:** `POST /api/auth/login` with email and password returns a token valid for 1 hour. A wrong password and an unknown email return the same 401, so the API doesn't reveal which emails exist.
- **Tasks CRUD:** every endpoint requires the token. The owner is always the user in the token; the request body never carries a user id.
- **Data ownership:** another user's task returns **404**, not 403, so its existence is not revealed.
- **Validation in the entity:**
  - `title` is required, at most 200 characters;
  - `description` is optional, at most 1000 characters;
  - `status` is `Todo`, `InProgress` or `Done` (default `Todo`, any change allowed);
  - `dueDate` is optional and cannot be in the past. On update, a past date is accepted only if it didn't change, so an overdue task can still be edited.
- **Soft delete:** a deleted task disappears from every endpoint but stays in the database with the time it was deleted.
- **Consistent errors:** every 4xx and 5xx is ProblemDetails (`application/problem+json`). Validation errors are a 400 with errors per field. A 500 never includes the stack trace.

### Tech stack

.NET 10 · ASP.NET Core (controllers) · EF Core 10 + SQLite · JWT bearer (HS256) · xUnit v3 + `WebApplicationFactory`.

### Running the API

**Requirements:** [.NET 10 SDK](https://dotnet.microsoft.com/download). All commands run from `genai/TaskManagement`.

**1. Set the JWT signing key (once).** The key is never stored in the repo or in `appsettings.json`; in development it lives in user-secrets. It must be at least 32 characters, and the API won't start without it.

```bash
dotnet user-secrets set "Jwt:SigningKey" "<a random string of at least 32 characters>" --project src/TaskManagement.Api
```

To generate a random key in PowerShell (works in Windows PowerShell 5.1 and PowerShell 7):

```powershell
$bytes = New-Object byte[] 64
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes)) --project src/TaskManagement.Api
```

**2. Run it.**

```bash
dotnet run --project src/TaskManagement.Api
```

The API listens on `http://localhost:5285` (or `https://localhost:7281` with `--launch-profile https`). On startup it creates the SQLite database `src/TaskManagement.Api/taskmanagement.db` and the test users. To start from a clean database, stop the API and delete that file. The schema is created with `EnsureCreated`, which doesn't update an existing database.

### Test users

Seeded on startup, for demo only:

| Email | Password |
|---|---|
| `alice@example.com` | `Passw0rd!` |
| `bob@example.com` | `Passw0rd!` |

Use both to check data ownership: Bob cannot see, change or delete Alice's tasks.

### Endpoints

| Method | Route | Success | Errors |
|---|---|---|---|
| `POST` | `/api/auth/login` | 200 `{ accessToken }` | 400 empty fields · 401 wrong credentials |
| `POST` | `/api/tasks` | 201 + `Location` + task | 400 per field · 401 |
| `GET` | `/api/tasks` | 200 list of my tasks (`[]` if none) | 401 |
| `GET` | `/api/tasks/{id}` | 200 task | 401 · 404 |
| `PUT` | `/api/tasks/{id}` | 204 | 400 per field · 401 · 404 |
| `DELETE` | `/api/tasks/{id}` | 204 | 401 · 404 |

`PUT` replaces the whole task: a field left out is cleared, and a missing `status` becomes `Todo`.

### Example requests

```bash
# 1. Log in and keep the token
TOKEN=$(curl -s -X POST http://localhost:5285/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"alice@example.com","password":"Passw0rd!"}' | jq -r .accessToken)

# 2. Create a task -> 201 with Location: /api/tasks/1
curl -i -X POST http://localhost:5285/api/tasks \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"title":"Buy milk","description":"Two litres","status":"InProgress","dueDate":"2030-01-31"}'

# 3. List, get, update, delete
curl -H "Authorization: Bearer $TOKEN" http://localhost:5285/api/tasks
curl -H "Authorization: Bearer $TOKEN" http://localhost:5285/api/tasks/1
curl -i -X PUT http://localhost:5285/api/tasks/1 \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"title":"Buy oat milk","status":"Done"}'
curl -i -X DELETE -H "Authorization: Bearer $TOKEN" http://localhost:5285/api/tasks/1
```

The same in PowerShell:

```powershell
$base = "http://localhost:5285"
$token = (Invoke-RestMethod "$base/api/auth/login" -Method Post -ContentType "application/json" `
  -Body '{"email":"alice@example.com","password":"Passw0rd!"}').accessToken
$headers = @{ Authorization = "Bearer $token" }

Invoke-RestMethod "$base/api/tasks" -Method Post -Headers $headers -ContentType "application/json" `
  -Body '{"title":"Buy milk","status":"InProgress"}'
Invoke-RestMethod "$base/api/tasks" -Headers $headers
```

A validation error looks like this:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "status": ["The status must be Todo, InProgress or Done."] },
  "traceId": "00-…"
}
```

### Running the tests

```bash
dotnet test
```

The tests need no setup: the test host sets its own signing key and uses an in-memory SQLite database, so they don't touch your user-secrets or the local database file.

