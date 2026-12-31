# Trades: database design

> **Built** (steps 08 to 18b). The EF Core configurations and migrations are the source of truth; update this page in the same PR as a change to them.

This page describes structure only. Never add real names, holdings or amounts to it.

## Diagram

All tables are in the `trades` schema, for example `trades.Accounts`. Names follow [../conventions.md](../conventions.md#database). Every table except `FxRates` also has a `UserId` and implements `IUserOwned`.

```mermaid
erDiagram
    Brokers ||--o{ Accounts : "has"
    Brokers |o--o{ SecurityAliases : "names"
    Accounts ||--o{ ImportBatches : "has"
    Accounts ||--o{ AccountTransactions : "has"
    ImportBatches |o--o{ AccountTransactions : "adds"
    Securities ||--o{ SecurityAliases : "is known as"
    Securities |o--o{ AccountTransactions : "is traded in"
    Securities ||--o{ CompanyEvents : "has"
    Securities ||--o| SecurityPrices : "has"
    Securities |o--o{ CompanyEvents : "replaces the old one in"
    AccountTransactions |o--o| CompanyEvents : "pays for"
    Accounts ||--o{ ApprovedSales : "has"
    AccountTransactions |o--o| ApprovedSales : "is approved as"
    CompanyEvents |o--o{ ApprovedSales : "is approved as, per account"
    Accounts ||--o{ SellPlans : "has"
    Securities ||--o{ SellPlans : "has"
    Securities |o--o{ Reminders : "is about"

    Brokers {
        guid Id PK
        string Code "T1, T2, ..."
        string Name "private, can be renamed"
    }
    Accounts {
        guid Id PK
        guid BrokerId FK
        string Code "A1, A2, ..."
        string Name "private, can be renamed"
        string Note "optional, private"
        string AccountType
    }
    ImportBatches {
        guid Id PK
        guid AccountId FK
        string FileKind
        string FileHash
        date PeriodStartDate
        date PeriodEndDate
        datetimeoffset ImportedAt
    }
    AccountTransactions {
        guid Id PK
        guid AccountId FK
        guid SecurityId FK "null for cash rows"
        guid ImportBatchId FK "null if manual"
        string Type
        date TradeDate
        date SettleDate "optional"
        decimal Quantity "optional"
        decimal UnitPrice "optional, major units"
        string PriceCurrency "optional"
        decimal DisplayPriceUsd "optional, typed in, display only"
        decimal FxRateToGbp "optional"
        decimal FeesGbp
        decimal AmountGbp "signed, after fees"
        string SourceReference "optional"
        string RowHash "optional"
        string OriginalValues "set when corrected"
        string Note "optional"
    }
    Securities {
        guid Id PK
        string Name
        string Ticker "optional"
        string Isin "optional"
        string QuoteCurrency
        date DelistedDate "optional"
    }
    SecurityAliases {
        guid Id PK
        guid SecurityId FK
        guid BrokerId FK "null if the user added it"
        string Name
    }
    CompanyEvents {
        guid Id PK
        guid SecurityId FK
        string Type
        date EffectiveDate
        decimal SharesBefore "splits and mergers"
        decimal SharesAfter "splits and mergers"
        guid NewSecurityId FK "mergers only"
        guid CashAccountTransactionId FK "buyouts only, gives the account"
        decimal Quantity "buyouts only, null means all shares"
        string Note "optional"
    }
    ApprovedSales {
        guid Id PK
        guid AccountId FK
        guid AccountTransactionId FK "or CompanyEventId"
        guid CompanyEventId FK "or AccountTransactionId"
        date SaleDate
        decimal Quantity
        decimal ProceedsGbp
        decimal CostGbp
        int DaysHeld
        datetimeoffset ApprovedAt
    }
    YearLocks {
        guid Id PK
        int Year
        datetimeoffset LockedAt
    }
    SellPlans {
        guid Id PK
        guid AccountId FK
        guid SecurityId FK
        decimal TargetPrice
        string Currency
    }
    Reminders {
        guid Id PK
        guid SecurityId FK "null if general"
        string Text
        date DueDate "optional"
        bool IsDateGuess
        string Plan "optional, only a label"
        string Comment "optional, what was done"
        datetimeoffset DoneAt "null while to do"
    }
    SecurityPrices {
        guid Id PK
        guid SecurityId FK
        decimal Price
        string Currency
        datetimeoffset QuotedAt
        datetimeoffset CheckedAt
        string Source
    }
    FxRates {
        guid Id PK
        string Currency
        date RateDate
        decimal RateToGbp
    }
```

## What each table is for

| Table | Purpose | Added in step |
|---|---|---|
| `Brokers` | One broker: its code, which picks the file reader, and its private name | 08 |
| `Accounts` | One account at a broker: its code, and the private name the user gives it | 08 |
| `Securities`, `SecurityAliases` | One company or fund, and its other names: what each broker calls it, and old names the user adds | 09 |
| `AccountTransactions` | Everything that happened: buys, sells, dividends, interest, fees, tax, bonuses, deposits, withdrawals, company payments | 09 |
| `ImportBatches` | Which file was imported and the dates it covers. Used to find gaps. | 11 |
| `CompanyEvents` | Splits, mergers, buyouts and write-offs | 14b |
| `ApprovedSales` | The saved result of a sale the user approved | 15 |
| `YearLocks` | A year that can't be changed | 15 |
| `SecurityPrices` | The last known price of a company, live or typed in. A new one replaces it. | 17 |
| `FxRates` | Exchange rates: the latest one, and those of the days of foreign trades | 17 |
| `SellPlans` | The user's target sell price | 17 |
| `Reminders` | The user's notes, with the date to look at them again | 18b |

## Rules

- **Precision:** quantities, prices and FX rates are `decimal(28,10)`, set in each entity's configuration, because one provider exports 10 decimal places. GBP amounts keep the default `decimal(18,6)`.
- **`AmountGbp`** is the actual cash movement: negative for buys and fees, positive for sells and dividends. `FeesGbp` is already included in it.
- **Not stored, because it can be calculated:** holdings, average cost, the income and charges of a sale, unrealised P/L, percentages, suggested sales, whether an approved sale needs a review, and its company (from the transaction or event). Profit on an approved sale is `ProceedsGbp − CostGbp`.
- **Enums** (`AccountType`, `FileKind`, `Type`, `Source`, `Plan`) are stored as text so the data is readable.
- **`AccountTransactions` checks:** a buy or sell needs a security and a quantity, a quantity is always positive (`Type` gives the direction), fees are never negative, and a price needs a currency.
- **`CompanyEvents` checks:** a split or merger needs both share numbers, all numbers are positive, only a merger has a new security, and only a buyout has a payment.
- **`Reminders` check:** only a date can be a guess.
- **An `ApprovedSales` row** comes from exactly one of a transaction or a company event (check constraint).
- **Links stay inside one user's data.** A foreign key doesn't check the owner, so a handler loads the account, security or transaction through the user filter before linking to it. Isolation tests cover this.
- **No cascade deletes.** An account or security with transactions can't be deleted.
- **`FxRates`** is public market data with no owner, so it's shared by all users.

| Unique index | Why |
|---|---|
| `Brokers (UserId, Code)`, `Accounts (UserId, Code)` | No duplicate codes |
| `SecurityAliases (UserId, BrokerId, Name)` | A broker's name for a company means one security. So does a name without a broker. |
| `CompanyEvents (CashAccountTransactionId)`, where not null | A payment belongs to one buyout |
| `ApprovedSales (AccountTransactionId)` and `(CompanyEventId, AccountId)`, where not null | A sale is approved once. A write-off is one sale in each account. |
| `YearLocks (UserId, Year)` | A year is locked once |
| `FxRates (Currency, RateDate)` | One rate per currency per day |
| `SecurityPrices (SecurityId)` | One price per company |
| `SellPlans (AccountId, SecurityId)` | One target per holding |

`AccountTransactions` has a normal, **non-unique** index on `(AccountId, SourceReference)` and on `(AccountId, RowHash)`. Two genuine rows can be identical, so the import counts repeats instead of the database rejecting them.
