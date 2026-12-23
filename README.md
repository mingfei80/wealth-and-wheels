# wealth-and-wheels

A small, self-hosted household finance app with one login per household member. Each person's data is kept separate from everyone else's.

| Module | What it does | Status |
|---|---|---|
| **Trades** | Buy/sell history with realized P/L. Open positions are priced live for unrealized P/L, reported in GBP with the native currency alongside. | Planned |
| **Expenses** | Imports credit-card, gift-card and other statements (CSV), categorises the spending and reports it by year. | Planned |
| **Vehicles** | Maintenance and service history. | Later |

> **Status:** documentation only. The code arrives one small PR at a time; see [docs/roadmap.md](docs/roadmap.md).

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
| [docs/modules/expenses.md](docs/modules/expenses.md) | Expenses module design |
| [docs/modules/vehicles.md](docs/modules/vehicles.md) | Vehicles module (future) |
| [docs/pr-workflow.md](docs/pr-workflow.md) | One PR at a time, the size budget, and splitting big steps |
| [docs/roadmap.md](docs/roadmap.md) | The planned PRs |
| [docs/references.md](docs/references.md) | External repos we learn from, and what we take from each |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A trusted HTTPS dev certificate: `dotnet dev-certs https --trust` (once per machine)
- Coming in later steps: [Podman Desktop](https://podman-desktop.io/) or Docker (database, step 03), and Node.js LTS (web app, step 05)

### Run

```bash
dotnet run --project src/WealthAndWheels.AppHost
```

This starts everything through .NET Aspire. The console prints a link to the **Aspire dashboard**, where you can see each resource (currently just `api`), its logs, traces and health.

### Build

```bash
dotnet build
```

Warnings are errors, and the naming rules in `.editorconfig` are enforced at build time (see [docs/conventions.md](docs/conventions.md)).

### Project layout

```
WealthAndWheels.slnx
src/
  WealthAndWheels.AppHost/          # Aspire orchestration: what runs, and how it's wired together
  WealthAndWheels.ServiceDefaults/  # Shared: OpenTelemetry, health checks (/health, /alive), resilience
  WealthAndWheels.Api/              # ASP.NET Core Minimal API
```
