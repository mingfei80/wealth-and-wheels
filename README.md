# wealth-and-wheels

A small, self-hosted household finance app with one login per household member. Each person's data is kept separate from everyone else's.

| Module | What it does | Status |
|---|---|---|
| **Trades** | Buy/sell history with realized P/L. Open positions are priced live for unrealized P/L, reported in GBP with the native currency alongside. A summary shows what each account is worth and its total return. | Built |
| **Expenses** | Imports credit-card, gift-card and other statements (CSV), categorises the spending and reports it by year. | Planned |
| **Vehicles** | Maintenance and service history. | Later |

> **Status:** signing in and the Trades module work. The rest arrives one small PR at a time; see [docs/roadmap.md](docs/roadmap.md).

## Tech stack

- **Backend:** ASP.NET Core 10 Web API (Minimal APIs), vertical slice architecture
- **Frontend:** React 19 + TypeScript + Vite, Material UI (**free MIT packages only**)
- **Orchestration:** .NET Aspire (one command runs SQL Server, the API and the web app, plus a local observability dashboard)
- **Database:** SQL Server + Entity Framework Core
- **Auth:** ASP.NET Core Identity (cookie), no public sign-up

Details and the reasons behind each choice are in [docs/tech-stack.md](docs/tech-stack.md).

## Documentation

| Doc | Contents |
|---|---|
| [AGENTS.md](AGENTS.md) | The rules every contributor and AI agent follows |
| [docs/tech-stack.md](docs/tech-stack.md) | Stack and packages, with reasons |
| [docs/architecture.md](docs/architecture.md) | Vertical slices, multi-user isolation, data, auth, environments |
| [docs/conventions.md](docs/conventions.md) | Naming and linting rules (C# and TypeScript) |
| [docs/frontend.md](docs/frontend.md) | React structure and MUI usage rules |
| [docs/modules/trades.md](docs/modules/trades.md) | Trades module design |
| [docs/modules/trades-database.md](docs/modules/trades-database.md) | Trades table design, with a diagram |
| [docs/modules/expenses.md](docs/modules/expenses.md) | Expenses module design |
| [docs/modules/vehicles.md](docs/modules/vehicles.md) | Vehicles module (future) |
| [docs/pr-workflow.md](docs/pr-workflow.md) | One PR at a time, the size budget, and splitting big steps |
| [docs/roadmap.md](docs/roadmap.md) | The planned PRs |
| [docs/references.md](docs/references.md) | External repos we learn from, and what we take from each |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A trusted HTTPS dev certificate: `dotnet dev-certs https --trust` (once per machine)
- [Podman Desktop](https://podman-desktop.io/), for the development and test SQL Server containers:
  1. Install it. On Windows it sets up WSL2 if needed, which may ask for a restart.
  2. Create and start a **Podman machine** when prompted.
  3. In **Settings → Preferences**, turn on **Docker compatibility**. The tests use Testcontainers, which talks to the Docker API.
- [Node.js 24 LTS](https://nodejs.org/), for the web app. Aspire runs `npm install` for you.

Then, once per clone:

```bash
dotnet tool restore
```

### Household accounts

There's no sign-up page. Accounts are created when the API starts, from the API's user-secrets. They're stored on your machine and never committed. Add one block per person. Passwords need at least 15 characters, and any characters are allowed, so a passphrase of four or five random words works well:

```bash
cd src/WealthAndWheels.Api
dotnet user-secrets set "Seed:Users:0:Email" "first.person@example.com"
dotnet user-secrets set "Seed:Users:0:Password" "<a strong password>"
dotnet user-secrets set "Seed:Users:0:DisplayName" "First Person"
dotnet user-secrets set "Seed:Users:1:Email" "second.person@example.com"
dotnet user-secrets set "Seed:Users:1:Password" "<a strong password>"
dotnet user-secrets set "Seed:Users:1:DisplayName" "Second Person"
```

An account is only created if its email doesn't exist yet. Changing a password here later has no effect on an existing account. Once the accounts exist, you can remove the `Password` entries from user-secrets, so the passwords aren't stored in plain text on disk:

```bash
dotnet user-secrets remove "Seed:Users:0:Password"
dotnet user-secrets remove "Seed:Users:1:Password"
```

### Run

```bash
dotnet run --project src/WealthAndWheels.AppHost
```

This starts everything through .NET Aspire. The console prints a link to the **Aspire dashboard**, where you can see each resource (`sql`, `wealthdb`, `api`, `web`), its logs, traces and health. Open the **web** resource's URL and sign in with one of your household accounts.

- The first run downloads the SQL Server image, which takes a few minutes.
- The SQL Server container keeps running between runs, and its data lives in a Podman volume.
- The API applies EF Core migrations to this development database on startup.

### Build and test

```bash
dotnet build
dotnet test
```

- Warnings are errors, and the naming rules in `.editorconfig` are enforced at build time (see [docs/conventions.md](docs/conventions.md)).
- The integration tests start their own throwaway SQL Server container, so Podman must be running.
- CI runs both on every PR.

### Live database (optional)

The `live` launch profile points the app at a separately installed SQL Server instead of the container. Migrations are **never** applied to it automatically (see [docs/architecture.md](docs/architecture.md#environments-and-databases)).

```bash
dotnet user-secrets set "ConnectionStrings:wealthdb" "<your connection string>" --project src/WealthAndWheels.AppHost
dotnet run --project src/WealthAndWheels.AppHost --launch-profile live
```

Apply the migrations to the live database **before** the first run with this profile (see [Applying migrations to the live database](docs/architecture.md#applying-migrations-to-the-live-database)). The household accounts are created on startup, so their tables must already exist.

### Project layout

```
WealthAndWheels.slnx
src/
  WealthAndWheels.AppHost/          # Aspire orchestration: what runs, and how it's wired together
  WealthAndWheels.ServiceDefaults/  # Shared: OpenTelemetry, health checks (/health, /alive), resilience
  WealthAndWheels.Api/              # ASP.NET Core Minimal API
    Common/Persistence/             # AppDbContext, migrations
tests/
  WealthAndWheels.Api.IntegrationTests/   # Real SQL Server via Testcontainers
```

## Author

**Ming Fei Lam (Avery)**: design and development.

- GitHub: [@mingfei80](https://github.com/mingfei80)

## License

[MIT](LICENSE) © 2026 Ming Fei Lam (Avery)
