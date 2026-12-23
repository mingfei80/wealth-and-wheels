# Architecture

## Solution layout (target)

```
WealthAndWheels.slnx
Directory.Build.props            # net10.0, Nullable, TreatWarningsAsErrors, EnforceCodeStyleInBuild
Directory.Packages.props         # central package versions
src/
  WealthAndWheels.AppHost/       # Aspire orchestration
  WealthAndWheels.ServiceDefaults/   # OpenTelemetry, health checks, resilience
  WealthAndWheels.Api/
    Program.cs
    Common/
      Interfaces/                # IHandler, IEndpoint, ICurrentUser, IUserOwned
      Persistence/               # AppDbContext, entity configurations, Migrations/
      Pagination/                # PagedRequest, PagedList
    Features/
      Auth/
      Trades/
        TradesGroup.cs           # route group: /api/trades, RequireAuthorization
        CreateTrade/
          CreateTradeEndpoint.cs
          CreateTradeRequest.cs
          CreateTradeResponse.cs
          CreateTradeRequestValidator.cs
          CreateTradeHandler.cs
        GetTrades/ ...
      Expenses/
      Vehicles/
  web/                           # React app (see frontend.md)
tests/
  WealthAndWheels.Api.UnitTests/
  WealthAndWheels.Api.IntegrationTests/
  WealthAndWheels.Api.ArchitectureTests/
```

## Vertical slices

Code is grouped **by feature and use case**, not by technical layer. The folder shape follows [SSW.VerticalSliceArchitecture](references.md): one folder per use case, one file per type.

```csharp
// Common/Interfaces
public interface IHandler<in TRequest, TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
```

- Each `{UseCase}Endpoint` implements `IEndpoint`. It maps one route on its feature's group and calls its handler.
- Endpoints and handlers are discovered by a small **assembly scan** at startup. No mediator library is involved.
- A FluentValidation **endpoint filter** runs the slice's validator and returns `400 ValidationProblem` on failure.
- Endpoints use `.WithName("CreateTrade")` so the generated TypeScript client gets clean method names.
- **Slices don't reference other slices.** Shared code goes in `Common/`. An architecture test enforces this.
- List endpoints page with `page`, `pageSize` (default 10, max 100), `sortBy` and `sortDirection`.

## Multi-user isolation

Every user-owned entity implements:

```csharp
public interface IUserOwned
{
    string UserId { get; set; }
}
```

`AppDbContext`:

- **Global query filter.** `OnModelCreating` finds every `IUserOwned` entity type and applies a **named** query filter, `AppDbContext.UserOwnedFilter` (`e => e.UserId == CurrentUserId`). Being named, it can sit alongside a feature's own filters without either overwriting the other. When nobody is signed in, queries return no rows. Without the filter, one household member could see another's data.
  - The filter only applies to entity types registered **before** the loop runs. Register entities with `IEntityTypeConfiguration<T>` in the Api assembly; `ApplyConfigurationsFromAssembly` picks them up first.
  - It also makes `UserId` an `nvarchar(450)` column, required and indexed.
- **Stamping.** `SaveChanges` and `SaveChangesAsync` set `UserId` on added entities from `ICurrentUser`. They throw if nobody is signed in, if a modified or deleted row belongs to another user, or if a row's owner is changed.
- **Integration tests** (`tests/WealthAndWheels.Api.IntegrationTests`) prove that user A cannot read or change user B's rows. They use a test-only `TestNote` entity, so the rules are tested before any feature exists.
- `AppDbContext` is registered **without pooling**, because it depends on the scoped `ICurrentUser`.

## Financial precision

```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder builder)
{
    builder.Properties<decimal>().HavePrecision(18, 6);
}
```

- Prices, quantities, amounts and FX rates are all `decimal`.
- Each amount is stored next to its **currency code** (see [modules/trades.md](modules/trades.md)).

## Authentication

- **ASP.NET Core Identity**, cookie authentication. The cookie is `HttpOnly`, `Secure` and `SameSite=Strict`.
- In development, the Vite dev server proxies `/api` to the API, so the browser sees one origin. That keeps the strict cookie settings working.
- **No public registration.** Household accounts are seeded at startup from configuration (user-secrets locally) under `Seed:Users`.
- Endpoints: `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`.
- Every feature route group calls `.RequireAuthorization()`.
- Lockout is enabled after repeated failed logins.

## Environments and databases

| Environment | SQL Server | Migrations |
|---|---|---|
| **Development** (`https` profile, the default) | A container started by Aspire (`AddSqlServer("sql").WithDataVolume()`, persistent lifetime), running on Podman | Applied on API startup, because the AppHost sets `Database__AutoMigrate=true` |
| **Tests** | A throwaway container started by Testcontainers (one per test run), reset with Respawn before each test | `EnsureCreated` on the test model |
| **Live** (`live` profile) | A separately installed SQL Server. The AppHost `live` launch profile sets `UseLiveDatabase=true`, which switches to `AddConnectionString("wealthdb")`, with the value kept in AppHost user-secrets. | **Never automatic.** Generate an idempotent script (`dotnet ef migrations script --idempotent`), review it, then apply it by hand. |

Agents and automated tooling must never connect to the live database.

**Auto-migration is off by default.** The API applies migrations only when `Database:AutoMigrate` is `true`, and only the AppHost's development branch sets it. If the setting is missing, the API leaves the database alone.

### Migrations

```bash
dotnet tool restore    # once: installs the repo's pinned dotnet-ef
dotnet ef migrations add <Name> --project src/WealthAndWheels.Api --output-dir Common/Persistence/Migrations
```

`DesignTimeDbContextFactory` lets `dotnet ef` build the model without a database connection.

Rules:

- **One migration per schema change**, in the same PR as the change, with a name that says what it does (`AddIdentity`, `AddTradeRecord`). No empty migrations.
- **Read the generated `Up()` before committing.** EF can mistake a rename for a drop and re-add, which loses data. Fix the model, or edit the new migration, before it's applied anywhere.
- **Never edit a migration that has been merged or applied.** Add a new one. `dotnet ef migrations remove` is only for a migration that hasn't left your branch.
- Migrations are generated code. They're excluded from the PR size budget and from style rules.

### Applying migrations to the live database

This is always done by a person, never by the app or an agent. It's first needed after step 04, which adds the first tables.

1. **Back up the live database** (SSMS: right-click the database → *Tasks* → *Back Up…*).
2. **Generate an idempotent script.** It checks `__EFMigrationsHistory` and skips migrations that are already applied, so running it twice is safe:

   ```bash
   dotnet ef migrations script --idempotent --project src/WealthAndWheels.Api -o migrate.sql
   ```

3. **Read `migrate.sql`.** Look for `DROP` statements or anything unexpected.
4. **Run it against the live database** in SSMS (or Azure Data Studio / `sqlcmd`).
5. Start the app with the `live` profile and check that it works.

Don't commit `migrate.sql`: it's a build output and easy to regenerate (it's in `.gitignore`).

## Observability

`ServiceDefaults` wires up OpenTelemetry logs, traces and metrics, and health checks (`/health`, `/alive`). The Aspire dashboard shows all of them locally.
