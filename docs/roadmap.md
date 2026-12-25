# Roadmap

We work **one PR at a time**. A PR is merged before the next one starts. Only when a step is too big for the [size budget](pr-workflow.md) is it split into parts (`03a`, `03b`, ...).

## Foundation

| # | Branch | Scope |
|---|---|---|
| 01 | `docs` | Documentation, AI-agent rules, PR template, PR size check. **No code.** |
| 02 | `solution-skeleton` | `.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `global.json`, AppHost + ServiceDefaults + an empty Api with `/health`. Getting-started steps in the README. |
| 03 | `database` | `AppDbContext`, decimal convention, `IUserOwned` filter and stamping, SQL Server container in Aspire (Podman), `live` connection profile, migration tooling (first migration comes with step 04), Testcontainers + Respawn fixture, isolation test. |
| 04 | `auth` | Identity with cookie auth, seeded household accounts, login/logout/me endpoints, lockout, auth tests. |
| 05 | `web-skeleton` | Vite + React 19 + TS + MUI (free only), ESLint naming rules + Prettier, MUI Pro/Premium import ban + CI check, Aspire runs the web app, app shell with navigation and placeholder pages. |
| 06a | `api-client-a` | OpenAPI document written at build time, NSwag-generated TypeScript client with a CI check that it is up to date, react-query setup. |
| 06b | `api-client-b` | Login page, signed-in user, protected pages, logout. (The login page moved here from 05, so it uses the generated client from the start.) |

## Modules: planned later

Trades, Expenses and Vehicles are **not planned yet**. The module docs ([trades](modules/trades.md), [expenses](modules/expenses.md), [vehicles](modules/vehicles.md)) are early drafts.

After step 06, each module gets its own planning step: requirements are confirmed, its doc is updated, and its PRs are added to this table. Only then does building start.
