# Naming conventions and linting

These rules are enforced by tooling. A rule that isn't enforced will drift.

| Layer | Config | Rules |
|---|---|---|
| Repo / folders | — | Repo and top-level folders use `kebab-case` (`wealth-and-wheels`). .NET project folders use `PascalCase` (`WealthAndWheels.Api`). |
| C# backend | `.editorconfig` + `Directory.Build.props` | See below |
| React + TypeScript | `eslint.config.js` + `.prettierrc` | See below |

## C#

`Directory.Build.props` sets `Nullable=enable`, `TreatWarningsAsErrors=true` and `EnforceCodeStyleInBuild=true`. With these settings, a naming violation fails `dotnet build`.

| Element | Rule | Example |
|---|---|---|
| Types, methods, properties, constants | `PascalCase` | `TradeRecord`, `GetOpenPositions` |
| Interfaces | `I` + `PascalCase` | `IPriceProvider` |
| Private fields | `_camelCase` | `_currentUser` |
| Parameters, locals | `camelCase` | `buyPrice` |
| Async methods | `Async` suffix | `HandleAsync` |
| Slice files | `{UseCase}{Kind}.cs` | `CreateTradeEndpoint.cs`, `CreateTradeRequestValidator.cs` |

Other rules:

- File-scoped namespaces. The namespace mirrors the folder (`WealthAndWheels.Api.Features.Trades.CreateTrade`).
- `var` when the type is obvious from the right-hand side.
- Primary constructors for dependency injection.

## TypeScript / React

ESLint flat config ([src/web/eslint.config.js](../src/web/eslint.config.js)) with `typescript-eslint` (strict type-checked rules), `eslint-plugin-react-hooks`, `@typescript-eslint/naming-convention` for names in code, and `eslint-plugin-check-file` for file names (`.tsx` files `PascalCase`, `.ts` files `camelCase`; `main.tsx` is the one exception). Prettier handles formatting; ESLint doesn't argue with it.

| Element | Rule | Example |
|---|---|---|
| Component files and components | `PascalCase` | `TradeTable.tsx` |
| Hooks | `use` + `camelCase` | `useTrades.ts` |
| Variables, functions | `camelCase` | `totalGbp` |
| Boolean variables / props | `is` / `has` / `should` / `can` prefix | `isLoading`, `hasOpenPositions` |
| Types, interfaces | `PascalCase`, no `I` prefix | `TradeRow` |
| Constants | `UPPER_CASE` allowed for module-level constants | `DEFAULT_PAGE_SIZE` |

Prettier: single quotes, trailing commas, `printWidth` 100.
