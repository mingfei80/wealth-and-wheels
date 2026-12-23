# References

These repos are **for learning, not for copying wholesale**. Where they disagree with this repo's docs, **this repo's docs win**.

## Primary backend reference

### [SSWConsulting/SSW.VerticalSliceArchitecture](https://github.com/SSWConsulting/SSW.VerticalSliceArchitecture)

An actively maintained vertical slice template with Aspire, EF Core and SQL Server. Its reference slice is `src/WebApi/Features/Heroes/CreateHero/`.

**What we take:**
- Slice layout: `Features/{Feature}/{UseCase}/` with one file each for the endpoint, request, response and validator, plus a group per feature that sets the route prefix.
- `Common/` for shared infrastructure (`Interfaces/`, `Persistence/`, `Pagination/`).
- Paging conventions: `page`, `pageSize`, `sortBy`, `sortDirection`. Page values that are too large are clamped; an unknown sort column is rejected.
- Testing: integration tests against a real SQL Server with Testcontainers + Respawn, and architecture tests with NetArchTest.
- Agent guidance split into small rule files, and the idea of an `add-slice` skill for later.

**What we don't take** (and why):

| SSW uses | We use instead | Why |
|---|---|---|
| .NET 11 | .NET 10 | .NET 10 is the LTS release |
| FastEndpoints | Minimal APIs + `IHandler<TRequest, TResponse>` | Built into ASP.NET Core; one less framework to learn |
| Vogen strongly typed IDs | `Guid` IDs | Simpler for a small app |
| Ardalis.Specification | Plain EF Core LINQ in the handler | Queries live in their slice |
| ErrorOr | Typed results (`Results<Ok<T>, NotFound, ValidationProblem>`) | Built in |
| AwesomeAssertions, xUnit v3 | Shouldly, xUnit | Project choice (MIT) |
| No auth (by design) | ASP.NET Core Identity, cookie | We need per-user logins |
| Domain events, eventual consistency | Not used | Not needed at this scale |

## Background reading

| Repo | Useful for | Caveat |
|---|---|---|
| [jbogard/ContosoUniversityDotNetCore-Pages](https://github.com/jbogard/ContosoUniversityDotNetCore-Pages) | Where vertical slices came from (Jimmy Bogard coined the term) | Razor Pages + MediatR + AutoMapper, none of which we use |
| [jasontaylordev/CleanArchitecture](https://github.com/jasontaylordev/CleanArchitecture) | Aspire + SQL + React wiring, `.editorconfig` ideas | **Layered** Clean Architecture (Domain / Application / Infrastructure), not vertical slices. Don't copy its project structure. |
| [alan2207/bulletproof-react](https://github.com/alan2207/bulletproof-react) | Feature-folder React structure, ESLint import boundaries | Uses its own UI kit; we use MUI |
| [MUI templates](https://mui.com/material-ui/getting-started/templates/) | Dashboard layout shell (drawer, top bar) | Use only components from the free list in [frontend.md](frontend.md) |
| [MUI X Data Grid](https://mui.com/x/react-data-grid/) | Tables | Use the Community (MIT) features only |
| [github/awesome-copilot](https://github.com/github/awesome-copilot) | Example instruction text for C#, ASP.NET Core and React | A source of wording only. Our single source of agent rules is [AGENTS.md](../AGENTS.md). |
