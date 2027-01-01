# Expenses: database design

> **Built so far: `SpendingAccounts`, `StatementImports`, `Payments`, `CategoryGroups` and `Categories`.** The rest is planned: see [the steps](#what-each-table-is-for). Once a table is built, its EF Core configuration and migrations are the source of truth; update this page in the same PR as a change to them.

This page describes structure only. Never add real names, shops or amounts to it.

## Diagram

All tables are in the `expenses` schema, for example `expenses.Payments`. Names follow [../conventions.md](../conventions.md#database). Every table also has a `UserId` and implements `IUserOwned`.

```mermaid
erDiagram
    SpendingAccounts |o--o{ StatementImports : "has"
    SpendingAccounts ||--o{ Payments : "has"
    StatementImports |o--o{ Payments : "adds"
    StatementImports ||--o{ Orders : "adds"
    CategoryGroups ||--o{ Categories : "has"
    Categories |o--o{ Payments : "sorts"
    Categories |o--o{ ShopRules : "is given by"
    Orders ||--o{ OrderPayments : "is paid by"
    Payments ||--o{ OrderPayments : "pays for"

    SpendingAccounts {
        guid Id PK
        string FileFormat "E1, E2, ..., null for cash"
        string Name "private, can be renamed"
        string Note "optional, private"
        string AccountType "CreditCard, Bank, Wallet or Cash"
    }
    StatementImports {
        guid Id PK
        guid SpendingAccountId FK "null for order files"
        string FileKind
        string FileHash
        date PeriodStartDate
        date PeriodEndDate
        datetimeoffset ImportedAt
    }
    Payments {
        guid Id PK
        guid SpendingAccountId FK
        guid StatementImportId FK "null if typed by hand"
        date PaymentDate
        string Description "as on the statement"
        string ShopName "optional, from the rule"
        decimal AmountGbp "positive is money out, negative is money in"
        string Type "Spending, MoneyIn, Moved, Investment, Betting"
        guid CategoryId FK "null means to sort, or not spending"
        bool IsSetByHand
        string SourceCategory "optional, the category or kind of payment in the file"
        string SourceReference "optional"
        string RowHash "optional"
        string Note "optional"
    }
    CategoryGroups {
        guid Id PK
        string Name
        int SortOrder
    }
    Categories {
        guid Id PK
        guid CategoryGroupId FK
        string Name
        int SortOrder
    }
    ShopRules {
        guid Id PK
        string MatchText
        string ShopName "optional"
        string Type
        guid CategoryId FK "spending only"
    }
    Orders {
        guid Id PK
        guid StatementImportId FK
        string Kind "GiftCard or Marketplace"
        string OrderReference
        date OrderDate
        string ShopName "optional"
        string ItemNames "optional"
        decimal TotalGbp "face value or order total, never added up"
    }
    OrderPayments {
        guid Id PK
        guid OrderId FK
        guid PaymentId FK
    }
```

## What each table is for

| Table | Purpose | Step |
|---|---|---|
| `SpendingAccounts` | A card, bank account or wallet, or cash | 26, built |
| `StatementImports` | Which file was imported, and the dates for which it has every payment. Used to find gaps. | 26, built. Step 30 adds `FileKind`, and order files, which have no account. |
| `Payments` | Every payment. Totals read this table only. | 26, built. Step 27 added `CategoryId`, `ShopName` and `IsSetByHand`, and will add `Note`. |
| `CategoryGroups`, `Categories` | What the money was for | 27, built |
| `ShopRules` | The rules that give a payment its type and category | 27, built |
| `Orders`, `OrderPayments` | Gift card and marketplace orders, and the payments for them | 30 |

## Rules in the database

| Rule | How |
|---|---|
| Account names are unique | Unique index on `UserId`, `Name` |
| Only spending has a category | Check: `CategoryId` is null unless `Type` is `Spending`, on `Payments` and `ShopRules` |
| A reference is saved once per account | Unique index on `SpendingAccountId`, `SourceReference`, when it is not null |
| A file ends on or after the day it starts | Check on `PeriodStartDate` and `PeriodEndDate` |
| An imported payment can be recognised again | Check: it has a `SourceReference` or a `RowHash` |
| An order is saved once | Unique index on `UserId`, `Kind`, `OrderReference` |
| An order and a payment are linked once | Unique index on `OrderId`, `PaymentId` |
| One rule per text, and never an empty one | Unique index on `UserId`, `MatchText`, and a check |
| Group names are unique, and category names too, in all groups | Unique index on `UserId`, `Name` in both tables |
| An account or import with payments can't be deleted | Foreign keys restrict, with no cascade deletes |
| A category in use can't be deleted | Foreign keys restrict; join it with another category instead |
| A group with categories can't be deleted | Foreign key restricts; move its categories first |

## Notes

- **`RowHash` is not unique.** Equal rows on one day can both be real, so the import counts them.
- **Imports, rule changes and joins of categories run one at a time** (`PaymentLock`). Two imports at once would both see a row as new, and an import would miss a rule that is saved at the same moment.
- **`SourceReference` is saved only if the format gives every payment its own.** E2 reuses references for different payments, so its rows use `RowHash`.
- **Totals read `Payments` only.** `Orders.TotalGbp` is for display.
- **Unsorted payments** are those with type `Spending` and no `CategoryId`. Every imported payment starts that way.
- **Links stay inside one user's data.** A foreign key doesn't check the owner, so a handler loads the account through the user filter first, as in Trades.
- The names `SpendingAccounts` and `StatementImports` differ from `Accounts` and `ImportBatches` in Trades, so the generated API client has no clashes.
- Money uses the default `decimal(18,6)`.
