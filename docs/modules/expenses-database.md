# Expenses: database design

> **Built so far: `SpendingAccounts`.** The other tables are planned. Once a table is built, its EF Core configuration and migrations are the source of truth; update this page in the same PR as a change to them.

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
        string Description "as on the statement, personal details removed"
        string ShopName "optional, from the rule"
        decimal AmountGbp "positive is money out, negative is money in"
        string Type "Spending, MoneyIn, Moved, Investment, Betting"
        guid CategoryId FK "null means to sort, or not spending"
        bool IsSetByHand
        string SourceCategory "optional, from the file"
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
        string ShopName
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

## Rules in the database

| Rule | How |
|---|---|
| Account names are unique | Unique index on `UserId`, `Name` |
| Only spending has a category | Check: `CategoryId` is null unless `Type` is `Spending`, on `Payments` and `ShopRules` |
| A reference is saved once per account | Unique index on `SpendingAccountId`, `SourceReference`, when it is not null |
| An imported payment can be recognised again | Check: it has a `SourceReference` or a `RowHash` |
| An order is saved once | Unique index on `UserId`, `Kind`, `OrderReference` |
| An order and a payment are linked once | Unique index on `OrderId`, `PaymentId` |
| One rule per text | Unique index on `UserId`, `MatchText` |
| Category names are unique | Unique index on `UserId`, `Name` |
| A category in use can't be deleted | Foreign keys restrict; join it with another category instead |

## Notes

- **`RowHash` is not unique.** Equal rows on one day can both be real, so the import counts them.
- **Totals read `Payments` only.** `Orders.TotalGbp` is for display.
- **Unsorted payments** are those with type `Spending` and no `CategoryId`.
- The names `SpendingAccounts` and `StatementImports` differ from `Accounts` and `ImportBatches` in Trades, so the generated API client has no clashes.
- Money uses the default `decimal(18,6)`.
