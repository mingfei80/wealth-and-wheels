# AGENTS.md

These rules are for AI coding agents and for people. **This repo's docs win over any external reference, template or prior knowledge.** If a rule here conflicts with a doc in `docs/`, fix the doc mismatch as part of your change.

## Public repo: privacy first

This repository is **public**. Never commit:

- Personal data about household members: names, emails, addresses, account or card numbers, real holdings, amounts or statement extracts.
- Exception: the **author credit** (name and GitHub link in `README.md` and `LICENSE`) is intended. Keep it, and never add an email address to it.
- Broker, bank, card or wallet provider names. They have codes: `T1`, `T2`, ... in [Trades](docs/modules/trades.md) and `E1`, `E2`, ... in [Expenses](docs/modules/expenses.md).
- Machine details: local file paths, machine or SQL instance names, usernames.
- Secrets: connection strings, passwords, API keys. These live in .NET **user-secrets** (or environment variables) only.
- Real import files (`*.csv`, `*.xlsx`, `*.ods`, `*.pdf`, `*.ofx`, `*.qif`) or database files.

Examples, seed data and test fixtures must use **made-up** data. Before committing, check the diff for anything that looks personal.

## Commands

| Task | Command |
|---|---|
| One-time setup (pinned `dotnet-ef`) | `dotnet tool restore` |
| Run everything (SQL + API + web) | `dotnet run --project src/WealthAndWheels.AppHost` |
| Build (warnings are errors) | `dotnet build` |
| Backend tests (needs Podman or Docker running) | `dotnet test` |
| Add a migration | `dotnet ef migrations add <Name> --project src/WealthAndWheels.Api --output-dir Common/Persistence/Migrations` |
| Back up the development database (run by the user) | `./scripts/backup-dev-database.ps1 -Folder <folder outside the repo>` |
| Prepare the laptop for live (run by the user) | `./scripts/setup-live-service.ps1`, see [docs/live.md](docs/live.md) |
| Copy the development data to live, once (run by the user) | `./scripts/copy-to-live.ps1 -BackupFile <file>` |
| Put the latest `main` live (run by the user) | `./scripts/deploy-live.ps1` |
| Back up live every night (set up by the user) | `./scripts/backup-live.ps1 -Register` |
| Frontend lint / types / format | `npm run lint`, `npm run typecheck`, `npm run format` (in `src/web`) |
| Regenerate the API client (after changing an endpoint) | `dotnet build`, then `npm run generate:api` (in `src/web`) |

Before calling work done: build, tests and lint all pass.

## Architecture rules

Full detail: [docs/architecture.md](docs/architecture.md).

- **Vertical slices.** Each use case lives in its own folder, `src/WealthAndWheels.Api/Features/{Feature}/{UseCase}/`, which holds its endpoint, request, response, validator and handler. Don't create `Services/` or `Repositories/` layers.
- **Minimal APIs** with plain `IHandler<TRequest, TResponse>`. No MediatR, Wolverine or FastEndpoints. Each endpoint implements `IEndpoint` and is found automatically; copy the shape of `Features/Auth/`.
- **Endpoints require a signed-in user by default** (fallback policy). Only add `.AllowAnonymous()` when an endpoint must be public, and say why in a comment. Never add a registration endpoint: household accounts come from `Seed:Users`.
- **Don't weaken the auth settings** (password policy, hashing iterations, lockout, cookie flags) without a reason recorded in [docs/architecture.md](docs/architecture.md#authentication). Never log emails, passwords or tokens.
- **Every user-owned entity implements `IUserOwned`.** The named query filter `AppDbContext.UserOwnedFilter` scopes every query to the signed-in user. Never bypass it with `IgnoreQueryFilters()` unless a code comment explains why. Never set `UserId` yourself: `SaveChanges` does it.
- **Register entities with an `IEntityTypeConfiguration<T>` class** in the Api project. `AppDbContext` picks them up automatically; don't edit `OnModelCreating` for each entity.
- **Each new user-owned entity gets an isolation test**: user B can't read it, and can't change it.
- **Money and quantities are `decimal`**, never `float` or `double`. The database maps them as `decimal(18,6)` by default; trade quantities, prices and FX rates use `decimal(28,10)` ([docs/modules/trades-database.md](docs/modules/trades-database.md)).
- **List endpoints page** (`page`, `pageSize`, `sortBy`, `sortDirection`).
- Validation uses FluentValidation, mapping uses Riok.Mapperly, and CSV parsing uses CsvHelper.

## Packages

- **Versions live only in `Directory.Packages.props`** (central package management). Project files reference packages without a `Version`.
- Shared build settings live in `Directory.Build.props`. Don't repeat `TargetFramework`, `Nullable` and the like in project files.
- **Never suppress a vulnerability warning (NU1901–NU1904).** If a dependency pulls in a vulnerable package, pin the fixed version in the "Security pins" group of `Directory.Packages.props`, with the advisory ID and a note on when to remove the pin.
- Aspire 17 adds projects by path: `builder.AddDotnetProject("name", "../Project/Project.csproj")`. The generic `AddProject<T>` is obsolete.
- **Stay on .NET 10 packages.** EF Core and ASP.NET Core 11.x need .NET 11: use the latest 10.0.x.

## Tests

- xUnit v3 on Microsoft Testing Platform (set in `global.json`), with Shouldly assertions.
- Integration tests use a real SQL Server from Testcontainers, shared per run and reset with Respawn before each test. Don't mock `AppDbContext`.
- Test method names may use underscores: `Method_Result_WhenCondition`.

## Database safety

- Development and tests use the **containerised** SQL Server that Aspire / Testcontainers start (Podman or Docker).
- The development database may hold the user's **real data**. Never delete or reset it or its container volume, and never copy its contents into code, tests, docs, logs or PRs.
- The **live** database is a separately installed SQL Server. Agents must **never** connect to it, run migrations against it, or change its connection settings.
- Migrations are applied automatically **only in Development**. Live migrations are applied by a person, with `scripts/deploy-live.ps1` ([docs/architecture.md](docs/architecture.md#applying-migrations-to-the-live-database)).
- `dotnet build` starts the API to write its OpenAPI document. Startup work that touches a database must stay inside the `IsDescribingApi` check in `Program.cs`, so a build never connects to one.
- One migration per schema change, named for what it does. No empty migrations. Never edit a migration that has been merged; add a new one.

## Frontend rules

Full detail: [docs/frontend.md](docs/frontend.md).

- **MUI free (MIT) packages only:** `@mui/material`, `@mui/icons-material`, `@mui/x-data-grid`, `@mui/x-charts`, `@mui/x-date-pickers`.
- **Never** add a `*-pro` / `*-premium` MUI X package or anything that needs a license key. If a feature needs Premium (row grouping, aggregation, Excel export), compute it in the API or build it with free components.
- Feature-based folders (`src/features/{feature}/`). Use the generated API client; never hand-write request types the backend already defines.

## Naming and style

Full detail: [docs/conventions.md](docs/conventions.md). Linters enforce the C# and TypeScript rules, so a build or lint failure means a rule was broken.

- C#: `PascalCase` types and members, `_camelCase` private fields, `I` prefix on interfaces, `Async` suffix on async methods.
- Database: one schema per module and plural tables (`trades.Accounts`), set with `ToTable` in the entity configuration.
- Diagrams: Mermaid only. One C4 container diagram for the app, one table diagram per module. Update them in the same PR as the change.
- TypeScript: `PascalCase.tsx` components, `useCamelCase.ts` hooks, booleans prefixed with `is` / `has` / `should` / `can`.

## Pull requests

Full detail: [docs/pr-workflow.md](docs/pr-workflow.md).

- **One PR at a time**, following [docs/roadmap.md](docs/roadmap.md). Don't start work that isn't on the roadmap; modules get planned before they're built.
- **One concern per PR. At most 400 changed lines** in `src/` and `tests/` (generated files are excluded). CI enforces this.
- If a step is too big, split it into parts (`03a`, `03b` on branches `database-a`, `database-b`). Each part must build and pass tests on its own.
- Fill in the PR template.
