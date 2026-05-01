# Volunteer Broker

Volunteer Broker connects organisations that need voluntary services with volunteers who offer skills and time. Hours requested, offered, and delivered are tracked over time (see `docs/spec.md`).

## Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) 10.x (solution targets `net10.0`)
- [Node.js](https://nodejs.org/) LTS (for the React frontend under `src/web`)

## Repository layout

- `VolunteerBroker.sln` - .NET solution at repo root
- `src/VolunteerBroker.Api` - ASP.NET Core HTTP API (minimal APIs, OpenAPI in Development)
- `src/VolunteerBroker.Domain` - domain models
- `src/VolunteerBroker.Repositories` - SQLite repository contracts and manual SQL implementations
- `src/VolunteerBroker.Services` - application services and DI registration
- `src/VolunteerBroker.DbBootstrap` - CLI bootstrap utility that applies SQLite migrations
- `src/web` - React + TypeScript + Vite SPA (volunteer vs organisation routes)
- `tests/` - automated tests (`VolunteerBroker.Repositories.Tests`, `VolunteerBroker.Api.Tests`)
- `docs/` - specification and phased tasks (`spec.md`, `todo.md`)
- `data/` - environment hints and SQLite migration scripts (`data/sqlite/migrations`)

## Local configuration

| Area | Purpose |
|------|---------|
| API | `src/VolunteerBroker.Api/appsettings.json` and `appsettings.Development.json` - logging, CORS, and SQLite options (`Sqlite:ConnectionString`, `Sqlite:MigrationsPath`) |
| Frontend | `src/web/.env.development` - `VITE_API_BASE_URL` (see `src/web/.env.example`) |
| Shell env | `data/environment.example` - optional `ASPNETCORE_*` hints |

## Bootstrap SQLite

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\utils\bootstrap-sqlite.ps1
```

This applies SQL migrations in `data/sqlite/migrations` and creates the SQLite file if it does not exist.

## Run the API

From the repository root:

```bash
dotnet run --project src/VolunteerBroker.Api --launch-profile http
```

Default HTTP URL: `http://localhost:5085` (see `src/VolunteerBroker.Api/Properties/launchSettings.json`).

Health check: `GET /health` returns `Healthy` when the host is running.

### Actor-bound writes

Organisation-scoped writes require header `X-Organisation-Id` matching the organisation id on the route or owning resource.

Volunteer-scoped writes require header `X-Volunteer-Id` matching the volunteer id on the route or owning resource.

### Jobs (Phase 6)

Public discovery (no actor header):

- `GET /api/jobs/available` - open jobs visible across organisations (as of server UTC `now`).

Organisation (requires `X-Organisation-Id`):

- `GET /api/organisations/{organisationId}/jobs` - list that organisation's jobs
- `POST /api/organisations/{organisationId}/jobs` - create job (hours/week **or** task definition, date range, optional legacy link)
- `PUT /api/organisations/{organisationId}/jobs/{jobId}` - update job

Volunteer (requires `X-Volunteer-Id`):

- `POST /api/jobs/{jobId}/elections` - elect whole or partial (partial needs committed hours and/or task scope per API validation)
- `GET /api/volunteers/{volunteerId}/jobs/completed` - summary rows for commitments with status **Completed** (see `docs/spec.md`)

### Matching (service requests) + hour reports

- `POST /api/requests/{requestId}/matches` creates a request-to-offer match (organisation or volunteer actor rules apply as implemented in `Program.cs`).
- Hour transparency endpoints remain keyed to **service requests**: `/api/hours/organisations/{organisationId}/requests`, `/api/hours/volunteers/{volunteerId}/requests`, etc.

## Run the web app

```bash
cd src/web
npm install
npm run dev
```

Default Vite URL: `http://localhost:5173`. The volunteer and organisation pages include job discovery, elections, jobs-done summary, legacy service requests, matching, and hour transparency where implemented.

## Build

```bash
dotnet build
cd src/web && npm run build
```

## Testing

```bash
dotnet test
cd src/web && npm run lint
cd src/web && npm run test
```

## Run with Docker

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\utils\run-docker.ps1
```

What the script does:

- performs a clean Docker restart (`down --volumes`) so the run starts from a fresh state
- configures the local DB path at `data/db/volunteerbroker.db`
- starts the API in a .NET SDK container after restore/build
- starts the web app in a Node container and waits for both endpoints
- opens `http://localhost:5173` automatically (use `-NoOpenBrowser` to skip)

## Implemented vs planned

**Implemented through Phase 6:** SQLite-backed domain (including **Job** and **JobCommitment**), manual-SQL repositories, services, minimal APIs, React flows for volunteers and organisations, legacy **service request** CRUD and **request-to-offer matching**, hour transparency by service request, actor-bound headers for sensitive writes, volunteer **job board** (available jobs + whole/partial election), organisation **volunteer job** list and create form, jobs-done summary API/UI for **completed** commitments, repository/API/frontend tests, and documentation aligned with `docs/spec.md`.

**Follow-up (outside Phase 6 scope):** product backlog items such as authenticated sign-in replacing GUID lookup, transitioning job commitments from **Active** to **Completed** via API/UI, individual (non-organisation) job posters end-to-end, unified hour reporting that rolls up **Job** and **ServiceRequest** in one view, and tying **VolunteeringActivity** to job commitments. Track new work in `docs/todo.md` when prioritised.
