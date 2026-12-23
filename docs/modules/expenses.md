# Module 2: Yearly expenses and statement imports

> **Draft.** This module is not planned yet. Requirements are confirmed in its own planning step after roadmap step 06 (see [../roadmap.md](../roadmap.md)).

## Goal

Import statements (credit card, gift card, bank and similar), categorise each transaction, and report spending per year and per category.

## Entity

`ExpenseTransaction : IUserOwned`

| Field | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `UserId` | `string` | Set automatically; filtered globally |
| `Date` | `DateOnly` | Transaction date |
| `Merchant` | `string` | Description as it appears on the statement, trimmed |
| `Amount` | `decimal` | Positive = spend, negative = refund/credit |
| `Currency` | `string` (ISO 4217) | Defaults to `GBP` |
| `Category` | `string` | Defaults to a value from the merchant rules (later); the user can edit it |
| `Source` | `string` | e.g. `CreditCard`, `GiftCard`, `Bank` |
| `SourceAccount` | `string` | User-chosen label, **not** an account number |
| `ExternalTransactionHash` | `string` | Unique per user. Stops a re-import from creating duplicate rows. |

## Import

1. The user uploads a CSV and picks a **statement format** (one mapping per provider: column names, date format, sign convention).
2. `CsvHelper` parses the file using a `ClassMap` for that format.
3. Each row is normalised: date, trimmed merchant, amount with the correct sign.
4. `ExternalTransactionHash = SHA256(UserId | Source | SourceAccount | Date | Amount | Merchant | occurrence index)`. The occurrence index tells genuine same-day, same-amount repeats apart.
5. Rows whose hash already exists are **skipped and counted**, not duplicated.
6. The response reports how many rows were imported, skipped as duplicates, and rejected, with a reason for each rejection.

- Uploaded files are processed in memory and **not stored**.
- Test fixtures use made-up statements only.

## Reports

- Yearly total, monthly breakdown, and per category. Charts use `@mui/x-charts`.
- Complex reports may use raw SQL (`SqlQuery<T>`). It must still filter by `UserId`, because raw SQL bypasses the global query filter. Each report needs an isolation test.

## Planned slices

`ImportStatement`, `GetExpenses` (paged, filterable by year, category and source), `UpdateExpenseCategory`, `DeleteExpense`, `GetYearlyReport`.
