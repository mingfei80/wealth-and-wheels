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

- **Global query filter.** `OnModelCreating` finds every `IUserOwned` entity type and applies `e => e.UserId == _currentUser.Id`. Without the filter, one household member could see another's data.
- **Stamping.** `SaveChangesAsync` sets `UserId` on added entities from `ICurrentUser`, and throws if a modified or deleted entity belongs to a different user.
- An **integration test** proves that user A cannot read or change user B's rows.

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
| **Development** | A container started by Aspire (`AddSqlServer(...).WithDataVolume()`), running on Podman or Docker | Applied automatically on startup |
| **Tests** | A throwaway container started by Testcontainers, reset with Respawn | Applied by the test fixture |
| **Live** | A separately installed SQL Server. The AppHost `live` launch profile uses `AddConnectionString("wealthdb")`, with the value kept in user-secrets. | **Never automatic.** Generate an idempotent script (`dotnet ef migrations script --idempotent`), review it, then apply it by hand. |

Agents and automated tooling must never connect to the live database.

## Observability

`ServiceDefaults` wires up OpenTelemetry logs, traces and metrics, and health checks (`/health`, `/alive`). The Aspire dashboard shows all of them locally.
