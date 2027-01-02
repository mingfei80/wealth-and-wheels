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

## Module 1: Trades

Design: [modules/trades.md](modules/trades.md) and [modules/trades-database.md](modules/trades-database.md). Later steps may change as earlier ones are built, and any step over the size budget is split.

| # | Branch | Scope |
|---|---|---|
| 07 | `trades-plan` | This plan, the table design, and `.csv` / Excel files blocked from Git. **No code.** |
| 08a | `trades-accounts-a` | Brokers with a code and a private name: table, endpoints, isolation tests. Adds request validation, paging, and a test that checks the [database naming rules](conventions.md#database). |
| 08b | `trades-accounts-b` | Rename a broker. Accounts at a broker: table, endpoints, isolation tests. |
| 08c | `trades-accounts-c` | Screen to add and rename brokers and accounts. |
| 09 | `trades-transactions` | `Securities`, `SecurityAliases` and `AccountTransactions` tables with 10-decimal quantities, prices and rates. Shared price converter. |
| 10a | `trades-list-a` | Companies and funds: list, search and add. |
| 10b | `trades-list-b` | Transactions: add one by hand, and list them with filters, sorting and paging. |
| 10c | `trades-list-c` | Transactions screen with filters. Adds the free MUI data grid. |
| 10d | `trades-list-d` | Form to add a transaction by hand, and a new company from it. |
| 10e | `trades-list-e` | Change and delete transactions that were typed in by hand (API). |
| 10f | `trades-list-f` | Edit and delete buttons on the Transactions screen. |
| 11a | `import-t1-a` | Import table, and what every file reader returns. |
| 11b | `import-t1-b` | `T1` file reader. |
| 11c | `import-t1-c` | Preview of an import (API): repeat detection and gap warnings. Nothing is saved. |
| 11d | `import-t1-d` | Save an import (API). |
| 11e | `import-t1-e` | Import screen, and a script to back up the development database. First real import, into the development database, by the user. |
| 12a | `import-t3-a` | Code shared by the file readers, and what the T3 files need: two kinds of file, and cash paid by a company for its shares. |
| 12b | `import-t3-b` | T3 file reader, with personal details removed. |
| 12c | `import-t3-c` | Confirming company names (API), and warnings when a file belongs to another type of account or its other half is missing. |
| 12d | `import-t3-d` | Company names on the Import screen. T3 has the most history, so it is the best check against the old spreadsheet. |
| 13a | `import-t2-a` | Company names: ask before an ISIN is added to a company saved by name, and suggest the currency. Also the types and labels that the T2 import needs. |
| 13b | `import-t2-b` | T2 file reader. |
| 13c | `import-t2-c` | T2 files in the import: a warning when one of the two kinds is missing, and company events shown apart from problems. |
| 14a | `company-names` | A Companies screen: see a company's other names, add or move one, and join two companies saved by mistake. The company search also finds old names. In three parts: `company-names-a` (names API), `-b` (join API) and `-c` (screen). |
| 14b | `company-events` | Company events (splits, mergers, buyouts, write-offs), the shares held as a result, and warnings. In five parts: `company-events-a` (table and holdings calculation), `-b` and `-c` (API), `-d` and `-e` (screen). |
| 15 | `trades-matching` | Average cost, suggested sales, approve one or all, lock a year. In five parts: `trades-matching-a` (calculation), `-b` (approvals table and list of sales), `-c` (approve), `-d` (totals by year, lock a year) and `-e` (screen). |
| 16 | `trades-history` | Approved sales with their dividends, bonuses and charges, added up by year or by company. In four parts: `trades-history-a` (calculation), `-b` (API), `-c` (`GroupedTable` component) and `-d` (screen). |
| 17 | `trades-current` | What is still held, at live prices, with its unrealised P/L and income. In eight parts: `trades-current-a` (price provider), `-b` (ticker search), `-c` (API), `-d` (save and refresh prices), `-e` (screen), `-f` (find prices on the screen), `-g` (plan to sell) and `-h` (an estimate, "≈", of a currency charge that is hidden in an exchange rate). |
| 17b | `trades-share-currency` | A switch on Current that shows foreign shares in their own currency, to compare with a broker that does the same. |
| 18 | `trades-summary` | What the accounts are worth, their cash and total return, and the dividends, bonuses, interest and fees by the year they are paid. In three parts: `trades-summary-a` (API), `-b` (messages and money cells shared by the screens) and `-c` (screen). The check against the old spreadsheet is done outside this repo, because it needs real data. |
| 18b | `trades-reminders` | Notes with a date, so an important date isn’t missed. In four parts: `trades-reminders-a` (table and API), `-b` (screen), `-c` (delete, a count in the menu, and an icon on Current) and `-d` (price now and average price). |
| Later | `late-payments` | Extra cash from a company after its shares are gone, for example a right from a takeover. It counts as a sale of 0 shares at no cost, in the year it is paid, so the year of the takeover stays locked. Built when the first such payment arrives, because the brokers’ files must show what it looks like. |
| Later | `trade-charges` | Dealing fee, stamp duty and currency charge of a trade stored apart, instead of one amount. Changes a table, so back up first. |

## Live on one laptop

For family use on a single laptop, at no cost and with nothing reachable from another device. Development stays as it is: Aspire, Vite and SQL Server in Podman.

**Decided:**

- **App:** one Windows service. The API also serves the built web pages, so live needs neither Aspire nor Vite.
- **Database:** SQL Server 2025, installed on Windows.
- **Address:** `https://wealth-wheels.localhost`, with a free self-signed certificate. Its own name keeps the live sign-in cookie apart from development's.
- **CI/CD:** GitHub tests every PR, as now. A person deploys with a script. No self-hosted GitHub runner: this repo is public, so a stranger's PR could run code on the laptop.

Agents write and test these scripts against development or throwaway databases only. A person runs them against live.

| # | Branch | Scope |
|---|---|---|
| 19 | `live-plan` | This plan. **No code.** |
| 19b | `sql-server-2025-tests` | The tests run on SQL Server 2025, the version of live. The development database stays on 2022 for now. |
| 20 | `live-web-pages` | The API serves the built web pages outside development, from the same address as `/api`. Tests that the pages open without signing in and that the API still requires it. |
| 21 | `live-service` | The API runs as a Windows service that only this laptop can reach, and writes its own logs. A one-time setup script creates the certificate and the service. Settings and passwords stay outside the repo. |
| 22 | `live-deploy` | A deploy script: build the latest `main`, back up live, show the database changes and wait for a yes, then update and restart the app. It stops if a step fails, and the docs say how to go back. Replaces the AppHost `live` profile. |
| 23 | `live-backup` | A nightly backup with Windows Task Scheduler, a check that a backup can be restored, and how to keep an encrypted copy off the laptop. |
| 24 | `live-database-label` | A Live or Development label in the top bar, and the steps to copy the development database to live. A person then does the copy by backup and restore. It only goes one way, from SQL Server 2022 to 2025, so the original backup is kept. |
| Later | `sql-server-2025` | The development container moves to SQL Server 2025 too. It only goes one way, so after the real data is in live, and with a backup first. |

## Module 2: Expenses

Design: [modules/expenses.md](modules/expenses.md) and [modules/expenses-database.md](modules/expenses-database.md). Later steps may change as earlier ones are built, and any step over the size budget is split into parts when it is reached.

| # | Branch | Scope |
|---|---|---|
| 25 | `expenses-plan` | This plan, the table design, and `.ods` and `.pdf` files blocked from Git. **No code.** |
| 26 | `expenses-import` | Accounts, payments, the E1, E2 and E3 readers, preview, save and the Import screen. In parts: `expenses-import-a` (move the import code that both modules need to `Common/`), `expenses-import-b` (the accounts), `expenses-import-c` (the tables for payments), `expenses-import-d` (the readers), `expenses-import-e` (the preview), `expenses-import-f` (the save, and the warning about gaps), `expenses-import-g` (the Accounts screen, and a menu with a part for each module), `expenses-import-h` (the Import screen), `expenses-import-i` (dates in the name of an E2 file). |
| 27 | `expenses-categories` | Groups, categories, payment types, shop rules, and the To sort screen. In parts: `expenses-categories-a` (the Payments screen), `expenses-categories-b` (the tables for groups and categories, and the default list), `expenses-categories-c` (add, rename and move them, in the API), `expenses-categories-d` (the Categories screen), `expenses-categories-e` (join two categories, delete an empty group), `expenses-categories-f` (the table for shop rules, and sorting at import), `expenses-categories-g` (add, change and delete rules, in the API), `expenses-categories-h` (load rules from a file, in the API), `expenses-categories-i` (the Shop rules screen), `expenses-categories-i2` (load a file on that screen), `expenses-categories-j` (shop, type and category on the Payments screen), `expenses-categories-k` and `expenses-categories-l` (To sort, in the API and on a screen), `expenses-categories-m` (change one payment by hand, with a note). |
| 28 | `expenses-months` | The Month and Year screens. In parts: `expenses-months-a` (Month, in the API), `expenses-months-b` (the Month screen), `expenses-months-c` (Year, in the API and on a screen). |
| 29 | `expenses-more-accounts` | The E4 and E5 readers, and a check of the balance they print. In parts: `expenses-more-accounts-a` (E4), `expenses-more-accounts-b` (E5). |
| 30 | `expenses-orders` | Gift card and marketplace orders, linked to their payments. |
| 31 | `expenses-older-years` | The older years, from the old workbooks, with the E0 reader. Cash payments can use the same file. |

## Modules: planned later

Vehicles is **not planned yet**. Its [module doc](modules/vehicles.md) is an early draft.

Each module gets its own planning step: requirements are confirmed, its doc is updated, and its PRs are added to this page. Only then does building start.
