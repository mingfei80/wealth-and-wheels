# Architecture

## Containers and data flow

A [C4 container diagram](https://c4model.com/diagrams/container). The numbers show the order data moves in for the [Trades module](modules/trades.md).

```mermaid
C4Container
    title Wealth and Wheels: containers and data flow

    Person(user, "Household member", "Imports files, approves sales")
    System_Ext(broker, "Broker websites", "Export transaction files")

    System_Boundary(app, "Wealth and Wheels") {
        Container(web, "Web app", "React, TypeScript, MUI", "Shows the data. No calculations.")
        Container(api, "API", "ASP.NET Core, .NET 10", "Reads files, matches sales, calculates P/L")
        ContainerDb(db, "Database", "SQL Server", "Transactions, events, approved sales")
    }

    System_Ext(prices, "Price provider", "Live prices and FX rates")

    Rel(user, broker, "1. Downloads files")
    Rel(user, web, "2. Uploads files, approves", "HTTPS")
    Rel(web, api, "3. Sends files and decisions, gets results", "JSON")
    Rel(api, db, "4. Saves and reads", "EF Core")
    Rel(api, prices, "5. Gets prices and rates", "HTTPS")

    UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

In development, Aspire starts all three containers. Outside development, the API also serves the built web app (`Common/WebPages/`), so one program has both. The web app never talks to the database or the price provider directly.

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

- Each `{UseCase}Endpoint` implements `IEndpoint`. It maps one route on its feature's group (`{Feature}Group.cs`, e.g. `app.MapAuthGroup()`) and calls its handler. The auth slices (`Features/Auth/`) are the reference.
- Endpoints are discovered by a small **assembly scan** at startup (`Common/Endpoints/EndpointExtensions.cs`). No mediator library is involved.
- A slice that only calls a framework service (like `SignInManager` in the auth slices) does the work in the endpoint, with no separate handler. A handler is added when there's real logic to test on its own.
- A FluentValidation **endpoint filter** runs the slice's validator and returns `400 ValidationProblem` on failure. Add it with `.WithValidation<TRequest>()`.
- Endpoints use `.WithName("CreateTrade")` so the generated TypeScript client gets clean method names.
- **Slices don't reference other slices.** Shared code goes in `Common/`. An architecture test enforces this.
- Entities and their configurations live in `Features/{Feature}/Entities/`.
- List endpoints bind `PagedRequest` and return `PagedList<T>`. They page with `page`, `pageSize` (default 10, max 100), `sortBy` and `sortDirection`.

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
- Trade quantities, prices and FX rates override the default with `decimal(28,10)` in their entity configuration ([modules/trades-database.md](modules/trades-database.md)).
- Each amount is stored next to its **currency code** (see [modules/trades.md](modules/trades.md)).

## Authentication

ASP.NET Core Identity with cookie authentication (`Common/Identity/`). It's kept deliberately simple for a small household app, while following OWASP and NIST SP 800-63B rev 4 where that costs only a setting.

**Accounts and passwords**

- **No public registration.** There is no register endpoint. `UserSeeder` creates the household accounts at startup from `Seed:Users` in the API's user-secrets. It only creates accounts that don't exist, and never changes existing ones. It logs a count, never an email.
- **Passwords:** at least 15 characters, with **no** rules about digits, symbols or case. NIST rev 4 drops composition rules because they lead to predictable passwords; long passphrases are stronger.
- **Hashing:** Identity's PBKDF2-HMAC-SHA512 with **210,000 iterations** (OWASP's minimum; Identity's default is 100,000). Hashes made with fewer iterations are upgraded at the next sign-in.

**Signing in**

- **Lockout:** 5 failed sign-ins lock the account for 15 minutes. That's the brute-force protection; there's no extra rate limiter.
- Every failure returns the same 401 message, so the response doesn't say whether an account exists or is locked.

**Session cookie**

- Named `__Host-wealth-and-wheels.auth`. The `__Host-` prefix makes browsers require `Secure`, `Path=/` and no `Domain`, so the cookie can't be set for, or sent to, any other host.
- `HttpOnly` (JavaScript can't read it), `Secure` (HTTPS only), `SameSite=Strict`.
- Lasts 14 days and renews while you use the app. Without "remember me", the browser drops it when it closes.

**CSRF**

There is no anti-forgery token. Two things together cover it:
- The cookie is `SameSite=Strict`, so the browser never sends it on a request that another site starts.
- State-changing endpoints accept only a JSON body (or no body). An HTML form on another site can't send JSON, and a cross-origin script can't either, because there is no CORS policy. The browser blocks it.

If the app is ever served from a different origin than the API, this needs revisiting.

**Other**

- **Secure by default.** A fallback authorization policy requires a signed-in user on **every** endpoint. Only endpoints that call `.AllowAnonymous()` are public: `POST /api/auth/login`, the health checks (Development only) and the web pages (outside Development only), which have no data. Tests check this.
- The API answers **401 / 403** instead of redirecting to a login page. The web app decides what to show.
- In development, the Vite dev server proxies `/api` to the API, so the browser sees one origin. That keeps the strict cookie settings working. Outside development, the API serves the pages itself, so it is one origin there too.
- **Outside Development:** the exception handler returns ProblemDetails without stack traces, and HSTS and HTTPS redirection are on. [Live](live.md) only answers at its own address, and keeps the keys of its sign-in cookies in a protected folder, so a restart signs nobody out.
- **Later:** passkeys (WebAuthn), which ASP.NET Core Identity supports from .NET 10, for passwordless sign-in. They'd be planned as their own step.

| Endpoint | Auth | Result |
|---|---|---|
| `POST /api/auth/login` `{ email, password, rememberMe }` | Anonymous | 204 + cookie, 400 if fields are missing, 401 on failure |
| `POST /api/auth/logout` | Signed in | 204, cookie cleared |
| `GET /api/auth/me` | Signed in | 200 `{ id, email, displayName }`, otherwise 401 |

## Environments and databases

| Environment | SQL Server | Migrations |
|---|---|---|
| **Development** (`https` profile, the default) | A container started by Aspire (`AddSqlServer("sql").WithDataVolume()`, persistent lifetime), running on Podman | Applied on API startup, because the AppHost sets `Database__AutoMigrate=true` |
| **Tests** | A throwaway SQL Server 2025 container started by Testcontainers (one per test run), reset with Respawn before each test | `EnsureCreated` on the test model |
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
- **Never edit a migration that has been merged or applied.** Add a new one. To redo a migration that hasn't left your branch, delete its files (and the snapshot, if it's the only migration) and run `migrations add` again. `dotnet ef migrations remove` needs a database connection, so it fails at design time.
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
