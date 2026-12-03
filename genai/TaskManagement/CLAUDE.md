# TaskManagement API

REST API where each user signs in, gets a JWT and manages **only their own** tasks. ASP.NET Core (.NET 10, controllers), EF Core + SQLite, xUnit v3. This exercise is independent of `backend/`: never reference or copy code from it.

## Commands (run from `genai/TaskManagement`)

- Build: `dotnet build` (warnings are errors)
- Test: `dotnet test`
- Run: `dotnet run --project src/TaskManagement.Api`

## Layout

- `src/TaskManagement.Api`: the only production project.
- `tests/TaskManagement.Api.Tests`: unit tests on the entity and integration tests with `WebApplicationFactory`.
- `docs/STORIES.md`: stories and acceptance criteria. Work on one story at a time.
- `docs/prompts/`: log of the prompts used, in English. Do not edit unless asked.

## Prompt log

One file per prompt: `docs/prompts/P<epic>.<n>-<prompt-slug>.md`, where the slug says what the prompt does (e.g. `P0.1-generate-claude-md.md`, `P0.2-interview-ambiguities.md`). Format:

```markdown
# P0.1 – <prompt title>

**Story:** S0.1 – <story title>

## Prompt

> <the prompt exactly as given, in English>

## Technique

<the technique applied, e.g. project memory, plan mode, TDD>

## Claude's response

<what Claude produced, in one or two sentences>

## My decision

<what the user accepted, changed or rejected, and why>
```

## Team style

- Thin controllers: HTTP in, HTTP out; no business rules in them.
- DTOs are `record`s. Never return or bind entities. Map by hand.
- Every async method takes a `CancellationToken` and passes it down. No `.Result` or `.Wait()`.
- Errors as ProblemDetails; validation errors as 400 with per-field errors.
- Every task query filters by the authenticated user's id. Another user's task returns 404.
- No secrets in code or in `appsettings.json`.
- Tests are named `Method_Scenario_Expected`.

## Scope

- Only what the current story asks for.
- Ask before adding a project, an interface or a NuGet package.
- Not wanted: repositories over EF Core, MediatR, AutoMapper, CQRS, generic services or base classes "for later".
- If a requirement is unclear, ask instead of inventing it.

## Workflow

- TDD: write the failing test first, then the minimum code to make it pass.
- Never change a test to make it pass. If you think the test is wrong, say so.
- Done = build with no warnings and all tests green.
- Never run `git commit` or `git push`. The user makes one commit per story.
