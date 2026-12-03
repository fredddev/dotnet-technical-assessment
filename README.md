# .NET Technical Assessment

This repository contains **the two exercises requested** in the .NET technical assessment:

| # | Exercise | Folder | Documentation |
|---|---|---|---|
| 1 | **Leave Management**: a full-stack web app (two ASP.NET Core Web APIs + an Angular frontend), built with Clean Architecture and TDD | [`backend/`](backend/), [`frontend/`](frontend/) | This README and the user story in [`docs/USER_STORY.md`](docs/USER_STORY.md) |
| 2 | **Generative AI tools**: a Task Management REST API built with Claude Code | [`genai/TaskManagement/`](genai/TaskManagement/) | Its **own README**: [`genai/TaskManagement/README.md`](genai/TaskManagement/README.md). Every prompt I used is in [`genai/TaskManagement/docs/prompts/`](genai/TaskManagement/docs/prompts/) |

Most of this README covers exercise 1. Exercise 2 is self-contained: see its README for how it was built, the prompts and how to run it.

---

## Contents

- [Repository layout](#repository-layout)
- [Exercise 1: Leave Management](#exercise-1-leave-management)
- [Getting started (local development)](#getting-started-local-development)
- [Running the tests](#running-the-tests)
- [API endpoints](#api-endpoints)
- [Requirements and how they are met](#requirements-and-how-they-are-met)
- [Design decisions and scope](#design-decisions-and-scope)

---

## Repository layout

```
dotnet-technical-assessment/
├── README.md                       this file
├── global.json                     test runner: Microsoft.Testing.Platform
├── .vscode/                        VS Code: launch both APIs (and the frontend) with F5
├── docs/
│   └── USER_STORY.md               user story and acceptance criteria (exercise 1)
├── backend/
│   ├── LeaveManagement.slnx        solution
│   ├── LeaveManagement.slnLaunch   Visual Studio: start both APIs with F5
│   ├── Directory.Build.props       .NET 10, nullable, warnings as errors
│   ├── Directory.Packages.props    central package versions
│   ├── src/
│   │   ├── LeaveManagement.Domain/          entities, value objects, business rules
│   │   ├── LeaveManagement.Application/     use cases (services), DTOs, validators, interfaces
│   │   ├── LeaveManagement.Infrastructure/  EF Core, repositories, migrations, seed, JWT, hashing
│   │   ├── LeaveManagement.Api.Common/      shared API setup: errors, logging, OpenAPI, CORS
│   │   ├── LeaveManagement.Auth.Api/        API 1: register, login, current user
│   │   └── LeaveManagement.Leaves.Api/      API 2: leave requests CRUD
│   └── tests/                      one test project per layer / API
├── frontend/
│   └── leave-management-web/       Angular app
└── genai/
    └── TaskManagement/             exercise 2 (own README)
```

---

## Exercise 1: Leave Management

### User story

> *As an employee, I want to request, view, edit and cancel my time off (vacation, sick or personal leave), so that I can plan my absences without emailing HR.*

A supporting story covers registering and logging in, so that each user only sees their own requests. The full acceptance criteria (AC-1 to AC-11) and what is out of scope are in [`docs/USER_STORY.md`](docs/USER_STORY.md). The main business rules:

- The end date cannot be before the start date.
- Vacation and personal leave cannot start in the past.
- A request cannot overlap another active (Pending or Approved) request of the same user.
- Vacation cannot exceed the yearly balance of 15 business days.
- Only **Pending** requests can be edited or cancelled.

### Architecture

The backend follows Clean Architecture. Dependencies point inwards:

```
Auth.Api ─┐
          ├──> Api.Common ──> Infrastructure ──> Application ──> Domain
Leaves.Api┘
```

| Project | Responsibility |
|---|---|
| **Domain** | `LeaveRequest` and `User` entities, the `DateRange` value object, `VacationPolicy`, `BusinessRuleException`. No dependencies. |
| **Application** | Services (`LeaveRequestService`, `AuthService`), DTOs, FluentValidation validators, and the interfaces it needs from outside (`ILeaveRequestRepository`, `IUserRepository`, `IPasswordHasher`, `IJwtTokenGenerator`). Depends only on Domain: no EF Core, no ASP.NET. |
| **Infrastructure** | Implements those interfaces: `ApplicationDbContext` (EF Core + PostgreSQL), repositories, the audit interceptor (`CreatedAt`/`UpdatedAt`), migrations, the demo seed, the password hasher and the JWT generator. |
| **Api.Common** | Setup shared by both APIs: ProblemDetails exception handler, Serilog, OpenAPI with a Bearer scheme, Scalar, CORS, health checks. |
| **Auth.Api** | API for users: register, login (issues a JWT), and an authorized `me` endpoint. |
| **Leaves.Api** | API for leave requests: CRUD plus the vacation balance. Every endpoint requires a JWT. |

Both APIs share the same Application and Infrastructure layers and the same database. Auth.Api issues the token and Leaves.Api validates it, with the same issuer, audience and signing key.

### Tech stack

- **Backend:** .NET 10, ASP.NET Core (controllers), EF Core 10 with PostgreSQL (Npgsql), FluentValidation, JWT Bearer authentication, Serilog, ProblemDetails (RFC 9457), OpenAPI + Scalar.
- **Backend tests:** xUnit v3 on Microsoft.Testing.Platform, NSubstitute, Shouldly, `WebApplicationFactory`, SQLite in-memory.
- **Frontend:** Angular 22 (standalone components, signals), Angular Material, Vitest.

---

## Getting started (local development)

This setup runs everything directly on your machine, without Docker, so you can edit the code and get hot reload on the APIs (`dotnet watch`) and on the frontend (`ng serve`).

### Prerequisites

| Tool | Version |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.x (tested with 10.0.402) |
| [Node.js](https://nodejs.org/) + npm | Node 22.x, npm 10.x |
| [PostgreSQL](https://www.postgresql.org/download/) | Running on `localhost:5432` |

The APIs connect with user `postgres` and password `postgres`. If your local PostgreSQL uses other credentials, change the `ConnectionStrings:LeaveManagementDb` value in both files:

- [`backend/src/LeaveManagement.Auth.Api/appsettings.Development.json`](backend/src/LeaveManagement.Auth.Api/appsettings.Development.json)
- [`backend/src/LeaveManagement.Leaves.Api/appsettings.Development.json`](backend/src/LeaveManagement.Leaves.Api/appsettings.Development.json)

You don't need to create the database yourself.

### 1. Clone and build the backend

```bash
git clone <repository-url>
cd dotnet-technical-assessment/backend
dotnet build
```

### 2. Start Auth.Api first (it creates and seeds the database)

```bash
# terminal 1 (from backend/)
dotnet run --project src/LeaveManagement.Auth.Api
```

When Auth.Api starts in the Development environment, it applies the EF Core migrations (this creates the `leavemanagement` database if it doesn't exist) and seeds the demo data. It listens on **http://localhost:5117**.

### 3. Start Leaves.Api

```bash
# terminal 2 (from backend/)
dotnet run --project src/LeaveManagement.Leaves.Api
```

It listens on **http://localhost:5198**.

> Use `dotnet watch --project <project>` instead of `dotnet run` to get hot reload while you edit.

### Or start both APIs from your IDE

Instead of steps 2 and 3, you can start both APIs with a single F5:

| IDE | How |
|---|---|
| **Visual Studio 2022** (17.9 or later) | Open `backend/LeaveManagement.slnx`, pick **Auth + Leaves APIs** in the startup dropdown next to the Start button, and press F5. The browser opens the Scalar API docs of each API. The profile is in [`backend/LeaveManagement.slnLaunch`](backend/LeaveManagement.slnLaunch). |
| **VS Code** (with the C# Dev Kit extension) | Open the repository folder, go to *Run and Debug*, pick **Backend: Auth + Leaves APIs** (or **Full stack: APIs + Angular** to start the frontend too), and press F5. The backend is built once before launching. The configuration is in [`.vscode/launch.json`](.vscode/launch.json). |
| **Rider** | Create a *Compound* run configuration with the `http` profiles of both API projects. |

Starting both at the same time is safe: Auth.Api creates and seeds the database **before** it starts accepting requests, and Leaves.Api doesn't touch the database until it receives a request (which needs a token from Auth.Api first).

### 4. Start the frontend

```bash
# terminal 3
cd frontend/leave-management-web
npm ci
npm start
```

Open **http://localhost:4200**. In development the Angular dev server forwards API calls through [`proxy.conf.json`](frontend/leave-management-web/proxy.conf.json):

| Path | Goes to |
|---|---|
| `/api/auth`, `/api/users` | Auth.Api (`http://localhost:5117`) |
| `/api/leave-requests` | Leaves.Api (`http://localhost:5198`) |

### Demo credentials

The seed creates two users, both with the password **`Demo123!`**:

| Email | Data |
|---|---|
| `alex@leavemanagement.dev` | 4 leave requests, one in each status (Pending, Approved, Rejected, Cancelled) |
| `sam@leavemanagement.dev` | 2 leave requests |

You can also create a new account from the **Create account** page.

### Useful URLs (Development only)

| URL | What |
|---|---|
| http://localhost:5117/scalar, http://localhost:5198/scalar | Interactive API docs (Scalar). Log in through Auth.Api, then paste the token into the Bearer field to call Leaves.Api. |
| http://localhost:5117/openapi/v1.json, http://localhost:5198/openapi/v1.json | OpenAPI documents |
| http://localhost:5117/health, http://localhost:5198/health | Health checks (they include the database) |

### Configuration notes

- The JWT signing key in `appsettings.Development.json` is for local development only. Both APIs must use the same `Jwt` values (issuer, audience, key).
- The seed only runs when the `users` table is empty. To start again from the demo data, see [Reset the database](#reset-the-database).
- CORS allows `http://localhost:4200` (`Cors:AllowedOrigins` in `appsettings.json`), for clients that call the APIs directly instead of through the proxy.

### Database: migrations and seed

Auth.Api applies the migrations and seeds the data when it starts, so for normal use you don't need anything from this section. Use these commands when you want to manage the database without starting the API. Run them from `backend/`.

**Install the EF Core CLI (once):**

```bash
dotnet tool install --global dotnet-ef
```

**Apply the migrations without starting the API.** This creates the `leavemanagement` database if it doesn't exist and applies any pending migration, using the connection string in Auth.Api's `appsettings.Development.json`:

```bash
dotnet ef database update --project src/LeaveManagement.Infrastructure --startup-project src/LeaveManagement.Auth.Api
```

**Seed data.** The seed can't be run on its own: it is C# code in [`ApplicationDbContextInitialiser`](backend/src/LeaveManagement.Infrastructure/Persistence/ApplicationDbContextInitialiser.cs), because it hashes the demo passwords and creates the requests through the domain rules. It runs every time Auth.Api starts in Development, but only inserts data when the `users` table is empty, so restarting the API never duplicates it.

**Add a new migration** (after changing the model):

```bash
dotnet ef migrations add <MigrationName> --project src/LeaveManagement.Infrastructure --startup-project src/LeaveManagement.Auth.Api --output-dir Persistence/Migrations
```

#### Reset the database

Drop the database, then start Auth.Api: it migrates and seeds again.

```bash
dotnet ef database drop --force --project src/LeaveManagement.Infrastructure --startup-project src/LeaveManagement.Auth.Api
```

### Troubleshooting

- **Leaves.Api returns 500 or the health check fails:** the database doesn't exist yet. Only Auth.Api runs the migrations: make sure it is running, and on the very first run wait until it has finished creating the database.
- **Connection refused / password authentication failed:** check that PostgreSQL is running and that the connection strings match your credentials.
- **Address already in use:** another process is using port 5117, 5198 or 4200. Stop it, or change `applicationUrl` in `Properties/launchSettings.json` and the targets in `proxy.conf.json`.

---

## Running the tests

### Backend

```bash
cd backend
dotnet test
```

The tests don't need PostgreSQL or any setup. The repository and API integration tests use an in-memory SQLite database, and the API test hosts set their own JWT settings.

| Test project | What it covers |
|---|---|
| `LeaveManagement.Domain.UnitTests` | Entities, `DateRange`, `VacationPolicy` |
| `LeaveManagement.Application.UnitTests` | `LeaveRequestService`, `AuthService` and the validators, with substituted repositories |
| `LeaveManagement.Infrastructure.IntegrationTests` | Repositories, the audit interceptor and the seed against SQLite; password hasher; JWT generator |
| `LeaveManagement.Api.Common.UnitTests` | ProblemDetails exception handler, claims helpers |
| `LeaveManagement.Auth.Api.Tests` | Controller unit tests + HTTP integration tests (register, login, `me`, 401) |
| `LeaveManagement.Leaves.Api.Tests` | Controller unit tests + HTTP integration tests for every endpoint |

To collect code coverage:

```bash
dotnet test -- --coverage
```

### Frontend

```bash
cd frontend/leave-management-web
npm test
```

The Vitest specs cover the auth service, guard and interceptor, JWT decoding, ProblemDetails mapping, the leave requests data service and the date-only helpers.

---

## API endpoints

### Auth.Api (`http://localhost:5117`)

| Method | Route | Auth | Responses | Description |
|---|---|---|---|---|
| `POST` | `/api/auth/register` | Anonymous | 201, 400, 409 | Create a user (full name, email, password). 409 if the email is taken. |
| `POST` | `/api/auth/login` | Anonymous | 200, 400, 401 | Log in and receive a JWT access token. |
| `GET` | `/api/users/me` | **Bearer** | 200, 401 | The logged-in user's profile. |
| `GET` | `/health` | Anonymous | 200, 503 | Health check. |

### Leaves.Api (`http://localhost:5198`)

Every endpoint requires a Bearer token (401 without one) and only works on the caller's own requests (404 for anyone else's).

| Method | Route | Responses | Description |
|---|---|---|---|
| `GET` | `/api/leave-requests?status={status}` | 200 | List my requests, optionally filtered by status. |
| `GET` | `/api/leave-requests/{id}` | 200, 404 | Get one request. |
| `GET` | `/api/leave-requests/balance` | 200 | My vacation balance for the current year. |
| `POST` | `/api/leave-requests` | 201, 400, 422 | Create a request. Returns `Location`. |
| `PUT` | `/api/leave-requests/{id}` | 204, 400, 404, 422 | Update a Pending request. |
| `DELETE` | `/api/leave-requests/{id}` | 204, 404, 422 | Cancel a Pending request (its status changes to Cancelled; the row is kept). |

Errors use ProblemDetails: **400** for validation errors (with the field errors), **422** when a business rule fails, **409** for conflicts, **404** for not found.

---

## Requirements and how they are met

### Exercise 1

| Requirement | How it is met |
|---|---|
| Web app with an API and a data layer, in .NET C# / ASP.NET Web API | Two ASP.NET Core Web APIs ([`Auth.Api`](backend/src/LeaveManagement.Auth.Api/), [`Leaves.Api`](backend/src/LeaveManagement.Leaves.Api/)) over a PostgreSQL database. |
| Clean Architecture | Domain → Application → Infrastructure → APIs, see [Architecture](#architecture). Application declares the interfaces it needs and Infrastructure implements them. |
| TDD | Every feature was written test first: the git history shows a `test(...)` commit with the failing tests before each `feat(...)` commit. |
| Informal user story | [`docs/USER_STORY.md`](docs/USER_STORY.md), with acceptance criteria that the tests check. |
| CRUD through API endpoints | `GET`/`POST`/`PUT`/`DELETE` on `/api/leave-requests` (see [API endpoints](#api-endpoints)). |
| Create a user, log in, store the user in the data | `POST /api/auth/register` and `POST /api/auth/login`. Users are stored in the `users` table with a hashed password. |
| **DB:** one table for the data and another for users | `leave_requests` and `users`, created by the EF Core migration [`InitialCreate`](backend/src/LeaveManagement.Infrastructure/Persistence/Migrations/). |
| **DB:** primary key + at least two more fields | `leave_requests`: `id` (PK), `user_id` (FK), `type`, `period_start`, `period_end`, `reason`, `status`, `created_at`, `updated_at`. `users`: `id` (PK), `email` (unique), `full_name`, `password_hash`, `created_at`, `updated_at`. |
| **API:** proper HTTP verbs, parameters and return values | 201 + `Location` on create, 204 on update/cancel, 404/400/422 as ProblemDetails, `[ProducesResponseType]` on every action, OpenAPI document. |
| **Second API:** create user, login, endpoints with and without authorization | Auth.Api: `register` and `login` (anonymous), `GET /api/users/me` (`[Authorize]`), `/health` (anonymous). |
| **Data access layer** | [`Infrastructure/Persistence`](backend/src/LeaveManagement.Infrastructure/Persistence/): `ApplicationDbContext`, entity configurations, `LeaveRequestRepository`, `UserRepository`, audit interceptor. |
| **Business logic layer**, independent from data and API | [`Domain`](backend/src/LeaveManagement.Domain/) (rules inside the entities, `DateRange`, `VacationPolicy`) and [`Application`](backend/src/LeaveManagement.Application/) (services + FluentValidation). Neither references EF Core or ASP.NET. |
| **Unit tests** for data access, business logic and API endpoints | Six test projects, one per layer, see [Running the tests](#running-the-tests). |
| **Frontend** with a framework, integrated with the backend | Angular app in [`frontend/leave-management-web`](frontend/leave-management-web/), calling both APIs. |
| Responsive and easy to use | Angular Material components and a layout that adapts to mobile; clear validation and server error messages on the forms. |
| CRUD for the use case | Request list with a status filter and the vacation balance, create and edit forms, and cancel with a confirmation dialog. |
| Structured code (components and state) | `core/` (auth service with signals, guard, HTTP interceptor, ProblemDetails mapping), `features/` (`auth/`, `leave-requests/` split into `data/`, `list/`, `form/`), `shared/` (reusable components and pipes). Lazy-loaded routes. |
| README with setup instructions | This file. |
| Seed data / credentials for the demo | [`ApplicationDbContextInitialiser`](backend/src/LeaveManagement.Infrastructure/Persistence/ApplicationDbContextInitialiser.cs) creates two users and six leave requests, see [Demo credentials](#demo-credentials). |

### Exercise 2: Generative AI tools

| Requirement | Where |
|---|---|
| RESTful task management API (CRUD; title, description, status, due_date; tasks belong to a user) | [`genai/TaskManagement/`](genai/TaskManagement/) |
| The prompt(s) used to generate it | [`genai/TaskManagement/docs/prompts/`](genai/TaskManagement/docs/prompts/): one file per prompt, in the order I sent them, each with Claude's response and my decision |
| The generated code | [`genai/TaskManagement/src/`](genai/TaskManagement/src/) and [`tests/`](genai/TaskManagement/tests/) |
| How I validated, corrected and improved the AI's output, and handled edge cases, authentication and validation | [`genai/TaskManagement/README.md`](genai/TaskManagement/README.md), sections [How I used AI to build it](genai/TaskManagement/README.md#how-i-used-ai-to-build-it) and [Validation, corrections and edge cases](genai/TaskManagement/README.md#validation-corrections-and-edge-cases) |

---

## Design decisions and scope

- **Two APIs, one database.** The exercise asks for a second API for users. Both hosts reuse the same Application and Infrastructure layers, so the business rules live in one place.
- **Cancel instead of delete.** `DELETE` changes a Pending request to Cancelled and keeps it as history. Cancelled requests no longer count towards the balance or overlaps.
- **Business rule errors vs validation errors.** Input format problems are caught by FluentValidation (400). Rules that depend on state, such as overlaps, the balance or the current status, are enforced by the domain and returned as 422.
- **Out of scope** (see [`docs/USER_STORY.md`](docs/USER_STORY.md)): the manager approval workflow (Approved and Rejected only exist in the seed data), public holidays in the business day count, refresh tokens and password reset.
