# Tech stack

## Core

| Area | Choice | Why |
|---|---|---|
| Backend | **ASP.NET Core 10 Web API**, Minimal APIs | .NET 10 is an LTS release. Minimal APIs keep each endpoint small and next to its slice. |
| Frontend | **React 19 + TypeScript + Vite** | Fast dev server, strict typing. |
| UI kit | **Material UI**, free MIT packages only | Mature components, including a free DataGrid and Charts. See [frontend.md](frontend.md). |
| Orchestration | **.NET Aspire** | One command starts SQL Server, the API and the web app, with a local observability dashboard (logs, traces, metrics). |
| Database | **SQL Server** + **EF Core** | Strong decimal support for money and quantities. EF Core migrations manage the schema. |
| Container runtime (dev) | **Podman Desktop** (Docker also works) | Runs the development SQL Server so the live database is never touched. Aspire uses it when `ASPIRE_CONTAINER_RUNTIME=podman` is set. |
| Auth | **ASP.NET Core Identity**, cookie | Individual logins per household member, with no third-party identity provider. |

## Backend packages

| Purpose | Package | Notes |
|---|---|---|
| ORM | `Microsoft.EntityFrameworkCore.SqlServer` | Use LINQ for normal queries and raw SQL (`SqlQuery<T>`) for complex yearly reports. No Dapper. |
| Aspire EF integration | `Aspire.Microsoft.EntityFrameworkCore.SqlServer` | Connection string, health checks and telemetry wired up by Aspire. |
| Mapping | `Riok.Mapperly` | Compile-time source generator: no reflection, and a mapping mistake shows up as a build error rather than at runtime. Not AutoMapper. |
| Validation | `FluentValidation` | Each slice owns its validator. |
| CSV import | `CsvHelper` | Parses credit-card, gift-card and broker CSV exports. |
| OpenAPI | `Microsoft.AspNetCore.OpenApi` | Built-in OpenAPI document generation. |
| TS client generation | `NSwag` | Generates TypeScript types and API calls from the OpenAPI document, so the frontend and backend can't drift apart. |
| Request handling | Plain `IHandler<TRequest, TResponse>` | No MediatR (it now needs a commercial licence and adds indirection) and no Wolverine (more framework than a small household app needs). |

## Testing

| Purpose | Package |
|---|---|
| Test framework | `xUnit` v3, run by Microsoft Testing Platform (`global.json`) |
| Assertions | `Shouldly` (MIT) |
| Integration tests | `Microsoft.AspNetCore.Mvc.Testing` + `Testcontainers.MsSql` (a real SQL Server in a container) |
| DB reset between tests | `Respawn` |
| Architecture rules | `NetArchTest.Rules` (for example: slices don't reference each other) |

## Frontend tooling

| Purpose | Tool |
|---|---|
| Server state / data fetching | `@tanstack/react-query` |
| Routing | `react-router` |
| Build and dev server | Vite, started by Aspire (`Aspire.Hosting.JavaScript`) |
| Language | TypeScript 6.0. Stay on 6.0.x until `typescript-eslint` supports TypeScript 7. |
| Lint | ESLint (flat config) + `typescript-eslint` + `eslint-plugin-react-hooks` + `eslint-plugin-check-file` (file names) |
| Format | Prettier |
