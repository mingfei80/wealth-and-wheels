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

## Database

| Element | Rule | Example |
|---|---|---|
| Schema | One per module, lowercase | `trades`, `expenses` |
| Tables | `PascalCase`, plural of the C# class | `Account` → `trades.Accounts` |
| Primary key | `Id` | `Id` |
| Foreign keys | The class it points to + `Id` (add a word in front if there are two) | `AccountId`, `NewSecurityId` |
| Dates | `date` ends in `Date`; `datetimeoffset` ends in `At` | `TradeDate`, `ImportedAt` |
| Money | Ends in the currency, or has a currency column next to it | `FeesGbp` |
| Booleans | Start with `Is`, `Has` or `Needs` | `NeedsReview` |
| Keys, indexes, checks | EF Core's default names; checks are `CK_{Table}_{Rule}` | `IX_Accounts_UserId` |

- Set the schema and table name in the entity's configuration: `builder.ToTable("Accounts", "trades")`.
- Put rules in the database as well as in code: foreign keys, unique indexes and check constraints.
- The ASP.NET Core Identity tables (`AspNet*`) and the migrations history keep their default names.

## Diagrams

Diagrams are Mermaid, inside the Markdown docs, so they are reviewed with the code. Keep to these:

| Diagram | How many | Where |
|---|---|---|
| C4 container, with numbered data flow | **One for the whole app** | [architecture.md](architecture.md#containers-and-data-flow) |
| Tables (`erDiagram`) | **One per module** | `modules/{module}-database.md` |
| Flow or state | Only if a process is hard to follow in words | `modules/{module}.md` |

- Update a diagram in the same PR as the change it shows.
- Diagrams show structure only, never real names, holdings or amounts.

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
