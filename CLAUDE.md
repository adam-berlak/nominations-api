# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Two apps in one repo:
- **Repo root** — ASP.NET Core (.NET 11) Web API for natural gas pipeline nominations, EF Core + SQLite. Deployed to Railway via the `Dockerfile`.
- **`nominations-ui/`** — Angular 22 dashboard (NgModule-based, not standalone) with SSR/prerendering via `@angular/ssr` + Express.

## Rules

- Never push to `main`. Work on a short-lived branch (`feature/...` or `fix/...`) and open a pull request.
- For any change touching more than one file, plan first. Show the plan and wait for my approval before editing.
- Add or update tests with every behavior change. Run `dotnet test NominationsApi.Tests` (and `npm test` for UI changes) before committing, and tell me the result.
- Generate migrations with `dotnet ef migrations add <Name>`. Never hand-write, rename, or edit an existing migration.
- Never commit secrets, tokens, or connection strings, and never put credentials in a git remote URL.
- Do not change the API shape (routes, request or response fields) without asking, since the Angular UI and the Railway deployment depend on it.
- Do not change the scheduling math without a test proving total scheduled volume never exceeds capacity.
- Keep commits small, and write the message to explain why, not just what.

## Commands

Backend (run from repo root):
```bash
dotnet run                                   # http://localhost:5034, OpenAPI at /openapi/v1.json (Development only)
dotnet test NominationsApi.Tests             # xUnit integration tests
dotnet test NominationsApi.Tests --filter "FullyQualifiedName~Schedule"   # single test / subset
dotnet ef migrations add <Name>              # new migration (needs dotnet-ef tool)
docker build -t nominations-api . && docker run -p 8080:8080 nominations-api
```
`NominationsApi.http` has sample requests. There is no `.sln`; the root `.csproj` excludes `NominationsApi.Tests/**` from compilation so the test project can live in a subfolder.

Frontend (run from `nominations-ui/`):
```bash
npm start              # ng serve
npm run build          # browser + server bundles in dist/nominations-ui/
npm test               # ng test (Vitest + jsdom)
npm run serve:ssr:nominations-ui   # run built SSR server (PORT, default 4000)
```
Prettier is configured in `nominations-ui/.prettierrc`.

## Backend architecture

- All endpoints live in `Controllers/NominationsController.cs`; the DbContext is injected directly (no service/repository layer). Request/response DTOs are records in `Models/NominationRequests.cs`, validated via data annotations + `[ApiController]`.
- `Status` is a string, not an enum. Valid values are the constants in `NominationStatus` (`Pending`, `Confirmed`, `Cut`); `PUT` validates against `NominationStatus.ValidValues`.
- **Scheduling** (`POST /api/nominations/schedule/{segment}`): only `Pending` nominations for the segment are considered. If total requested ≤ capacity, all become `Confirmed` with `ScheduledVolume = RequestedVolume`; otherwise all become `Cut` with `ScheduledVolume` pro-rated and **floored to 4 decimal places**. `RequestedVolume` is never modified. Each run also writes a `ScheduleRun` row, retrievable via `GET /api/nominations/{segment}/history`.
- Volumes are `decimal` with precision (18,4) configured in `NominationsDbContext`.

### Database / migrations
- Connection string `ConnectionStrings:Nominations` (default `Data Source=nominations.db`).
- On startup (non-Testing environments) `Program.cs` calls `Database.Migrate()`. Just before that, it records `AddScheduleRuns` as applied in `__EFMigrationsHistory` for older databases whose `ScheduleRuns` table came from a since-removed raw-SQL workaround (that migration was once undiscoverable because its Designer file lacked a `.cs` extension). Leave that step in place while such databases may still exist.

### Testing setup
- Tests are integration tests using `WebApplicationFactory<Program>` with environment `"Testing"` (`public partial class Program {}` at the bottom of `Program.cs` enables this).
- In `Testing`, `Program.cs` swaps SQLite for EF InMemory and skips migrations. The DB name is a GUID generated per `Program` execution, so each `WithWebHostBuilder` call gets an isolated database. The `AddDbContext` overload taking `IServiceProvider` is used deliberately so the environment is read at runtime — don't change it to `builder.Environment`, or tests will hit SQLite.
- Tests share a class fixture, so use unique shipper/segment names per test to avoid cross-test interference.

## Frontend architecture

- Single component `App` (`src/app/app.ts` / `app.html`) holds all UI: nominations list, create form, schedule form. `NominationService` wraps the API.
- The API base URL is **hardcoded** to the Railway production URL in `src/app/services/nomination.service.ts` — change it there to point at a local backend (`http://localhost:5034/api/nominations`). Backend CORS allows any origin.
- SSR caveats (from recent fixes):
  - All routes are prerendered (`app.routes.server.ts`), so HTTP calls are skipped during SSR via `isPlatformBrowser` checks in `ngOnInit`.
  - The server module uses `provideHttpClient(withFetch())`; the browser module uses `HttpClientModule`.
  - Subscription callbacks call `ChangeDetectorRef.detectChanges()` explicitly — keep doing this after mutating state from HTTP responses, or the view won't update.
