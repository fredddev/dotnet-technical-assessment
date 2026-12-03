# TaskManagement API – Generative AI Exercise

A REST API for managing tasks, built with **Claude Code** as the generative AI tool. This README explains what the API does, how to run it and, above all, **how I used AI to build it from scratch**.

---

## About the project

<!-- TODO: complete when the app is finished (features, tech stack, how to run, how to test). -->

Each user signs in, gets a JWT and manages **their own** tasks (create, list, update, delete). Tasks have a title, a status and an optional due date. Built with ASP.NET Core, EF Core and SQLite.

### Running the API

<!-- TODO: dotnet run / dotnet test commands, seeded users, example requests. -->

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
├── .claude/
│   ├── settings.json            permissions and hooks
│   ├── commands/story.md        /story <id>: the standard workflow for one story
│   └── agents/code-reviewer.md  independent reviewer, with no prior context
├── docs/
│   ├── STORIES.md               epics and stories with acceptance criteria
│   └── prompts/                 every prompt used, one file per prompt
├── src/TaskManagement.Api/
└── tests/TaskManagement.Api.Tests/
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

**`CLAUDE.md`**: generated with `/init` and trimmed by hand. It contains:

- **Commands** for build, tests and run, so Claude can verify its own work.
- **Team style:** thin controllers, DTOs as `record`, manual mapping, `CancellationToken` on every async method, ProblemDetails for errors, and tests named `Method_Scenario_Expected`.
- **Scope rules:** only what the current story asks for; no new projects, interfaces or packages without asking.
- **Workflow:** TDD; changing a test to make it pass is forbidden; one commit per story, made by me.

**`.claude/settings.json`**: Claude can build and run tests without asking for permission, but it cannot run `git commit` or `git push`. Those are reserved for the human.

**`/story <id>`**: a command that always repeats the same workflow: read the story → plan → failing test → minimal implementation → summary, without committing.

### 2. Divide and conquer: epics → stories

Each story is one session, one approved plan and one commit, so every diff can be reviewed in minutes.

| Epic | Story | Acceptance criteria |
|---|---|---|
| E0 Setup | S0.1 Solution and `CLAUDE.md` | Builds with no warnings; `dotnet test` runs |
| E1 Tasks | S1.1 `TaskItem` entity | `title` required (≤200); valid `status`; `due_date` not in the past |
| | S1.2 Persistence | EF Core + SQLite; FK to `User`; seeded users |
| | S1.3 CRUD endpoints | Correct HTTP verbs and status codes; 404 if not found |
| E2 Security | S2.1 Login and JWT | Login returns a token; no token → 401 |
| | S2.2 Data ownership | Another user's tasks → 404 |
| E3 Delivery | S3.1 Errors and edge cases | Consistent ProblemDetails; 400 with per-field errors |
| | S3.2 Documentation | README and `docs/prompts/` |

### 3. Tests, without overdoing it

About **12–15 tests**: unit tests on the entity (pure rules) and integration tests with `WebApplicationFactory` for endpoints, authentication and data ownership, which is where AI tends to fail. The goal is not 100% coverage, but that **every rule has a test that fails if the rule breaks**. To check this, I broke a rule on purpose and confirmed that its test failed.

### 4. Avoiding over-engineering

- Explicit rules in `CLAUDE.md` that forbid unnecessary patterns by name.
- Plan Mode: rejecting a file in the plan is cheaper than deleting it from the diff.
- "The minimum code that makes the test pass": anything without a test is not requested.
- Claude asks instead of inventing requirements.
- During review: "What in this diff can be deleted without breaking any test?"

### 5. Code review with a context-free agent

The agent that writes the code has its own justifications in context, so the review is done by the `code-reviewer` subagent. It only sees the diff, `CLAUDE.md` and the story, and reports bugs, missing tests, over-engineering and style deviations. For the security stories (S2.1 and S2.2) I also used a new, completely separate Claude Code session.

I classify each finding myself: **apply**, **reject (with a reason)** or **pending**. The reviewer can be wrong too.

---

## Validation, corrections and edge cases

### How I validated the AI's suggestions

- I reviewed the plan before any code was written.
- Green tests and a build with no warnings are the definition of "done".
- I read the full diff of every story.
- An independent agent reviewed every story.
- I tested the API by hand: login → token → CRUD → trying to access another user's task.
