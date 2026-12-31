# Module 1: Trades

> **Built**, except the steps marked "Later" in [../roadmap.md](../roadmap.md). Tables: [trades-database.md](trades-database.md).

## Goal

Replace a hand-kept spreadsheet. Import broker files, match buys with sells, let the user approve the result, and show:

- **History:** what was sold, and the profit or loss.
- **Current:** what is still held, priced live.
- **Summary:** what the accounts are worth, deposits, withdrawals, fees, interest and total return.

GBP is the reporting currency. All examples here are made up.

## How it works

```mermaid
flowchart LR
    F[Broker file] --> P[Preview]
    M[Manual entry] --> T[(Transactions)]
    P -->|new rows| T
    P -->|already saved| X[Skipped]
    P -->|needs a decision| D[User decides]
    D --> T
    T --> E[Apply company events]
    E --> S[Suggested sales]
    E --> C[Current]
    S -->|user approves| H[History, locked]
    L[Live price and FX rate] --> C
    T -->|cash| U[Summary]
    S --> U
    C --> U
```

## Rules

### Brokers, accounts and privacy

- A **broker** has a code (`T1`, `T2`, ...) and a name. The code picks the file reader. A broker without a reader works too, with manual entry only.
- An **account** belongs to one broker. It has a code (`A1`, `A2`, ...), a name, an optional note and a type.
- **A broker can have several accounts.** They share the file reader, confirmed company names and company events. Transactions, average cost, P/L, approvals and cash stay separate.
- **Names and notes are private.** The user types them in the app and can change them at any time. They are stored only in the database, so nobody has to remember what a code means. The app shows both, for example "A1 · My first account".
- **Full account numbers are not stored.** Nothing needs them. The last few digits can go in the note to tell accounts apart.
- **Never name a broker in this repo**: not in code, docs, tests, branches, commits or PRs. Use the codes.
- Company names, account details and broker files are never committed. Test files are made-up text inside the test code.
- The import drops file headers (client name, client number) and removes account and card numbers from descriptions. File names are not stored, because some contain an account number.

### Importing

- The user picks an account and one or more files, then sees a preview before anything is saved: **new**, **already saved** (skipped), **company event** (not saved, see below) and **needs a decision**.
- **A decision is needed for** an unknown company name, a row whose reference is already saved with different values, a date gap since the last import, a file that seems to belong to another account (its fee rows name a different account type, or its references are already saved there), or a number that doesn't fit the column. Numbers are never rounded silently.
- **Overlap is safe; gaps are not.** The next export should start on the last export's end date. The screen shows that date for each account **and file kind**, because some providers export more than one file per account, and one can be forgotten.
- **Repeats** are found by the broker's reference. Rows without one are compared by content and counted: if a file has two identical rows for a day and one is saved, one is new.
- **Files are sent as JSON** (the bytes as base64, with a size limit), not as a form upload. This keeps the [CSRF rule](../architecture.md#authentication) that endpoints accept only JSON.
- Imports can happen at any interval. Everything works from transaction dates, not import dates.

### File formats

| Broker | Watch out for |
|---|---|
| T1 | Prices are in major units (or `GBX`), in the currency the file states. Up to 10 decimal places. Includes the ISIN. Dividend rows have no reference. **The exchange rate is used both ways:** trades divide by it, dividends multiply. Buy totals include the fees; dividend totals are after tax. |
| T2 | Prices are in pence **or US cents**. Sells have a negative quantity. Trades come from the trade history file. The transaction history file repeats them as cash rows, so only its other rows are imported: dividends, interest and deposits. The import warns when one of the two kinds is missing. The commission is in GBP, but **the charges are in the currency of the price**. The exchange rate of a US trade has a currency charge inside it that no file lists. A payment's reference can be used twice, so payments are compared by content. A corporate action with a price is a sale; without one it is a company event. |
| T3 | Latin-1 text, with a header block above the columns. Prices are in pence, also for US shares. Fees aren't listed: they are the difference between the total and price × quantity. Splits and delistings are missing. Transfers between the capital and income accounts cancel out and are skipped. So is the `Income Re-Investment` row of a re-invested dividend, because the dividend and the buy have their own rows. A transfer without its other half means a file is missing, so the import warns. The two kinds look the same, so the rows tell them apart. A trading offer refund is saved as a positive fee. Name the files `2025-01-01 till 2025-06-30.csv`, so gaps can be found. |

**Every trade is checked:** the reader works out the total again from the quantity, price, rate and fees. A row that doesn't add up, or that has an unknown type or column, is shown as a problem and never saved or skipped silently.

**One price converter** is shared by all readers and the live price provider. The caller states the unit (pence, cents, pounds, dollars); it is never guessed from the size of the number. Prices are stored in major units.

### Company names

Brokers name the same company differently, and names change. Each company is one `Security` with a list of names per broker. The app suggests a match for a new name, and the user confirms it once. Share classes are different securities, so a match is never made without confirmation unless the ISIN is the same. When a file has an ISIN and a similar company is saved without one, the app asks if they are the same, and then remembers the ISIN.

The Companies screen shows every name of a company:

- **Old names** can be added. A search finds them, and imports use them for suggestions.
- **A broker's name can be moved or removed.** Only later imports change, because transactions don't remember the name they were imported with.
- **Two companies can be joined** when one was saved twice. The transactions and names move to the company that is kept. This is refused when the ISINs differ.

### Company events

Cash paid by a company for its shares (a takeover or tender offer) is imported as a `CompanyPayment`. The event that removes the shares is added on this screen.

Splits, mergers, buyouts and write-offs are recorded on one screen. **The original trades are never edited**; events are applied when holdings are calculated. An event applies to every account that holds the company, except a buyout, which applies to the account that was paid. On its day, an event counts before the trades.

| Event | Effect |
|---|---|
| Split (20 for 1) | Earlier quantities × 20 and prices ÷ 20. The cost doesn't change. |
| Merger | The shares and their cost move to another security. |
| Buyout | Treated as a sale at the cash received, for all shares or only some (a tender offer). It uses a saved `CompanyPayment`. |
| Write-off | Treated as a sale at £0. |

A **rename** isn't an event: the new name is added on the Companies screen. A **delisting** changes no shares. The holding stays open until it is sold, bought out or written off, and its price can be typed in.

- The screen shows the effect before saving, and saves only what it has shown. An event can be deleted and added again, but not edited.
- Where a file contains an event (T2 lists a split as two zero-price rows), the import shows it instead of saving trades, and the user records it on the screen.
- The app warns when more shares are sold than are held, or when a company payment has no event. The warning opens the form with everything that is already known. A buyout is refused on a day when the account held no shares.

### Profit and loss

- Matching is **per account**. A combined view per company is for reading only.
- **Average cost.** Each sale costs `quantity sold × average cost per share held`, including buying fees. The average carries on across years. Days held count from the first buy since the holding was last empty. Later buys change it only for the shares still held.
- **Past figures use the GBP amount the broker actually charged or paid.** The original currency price is for display only, such as the share currency view of Current. For providers that only give GBP, it is estimated from that day's FX rate and shown with "≈", or typed in by the user.
- **Unrealised P/L** is `live price × quantity × today's FX rate − cost`. The user can also enter a target sell price ("plan to sell") to see the total at that price.

Example: 10 shares cost £1,000 and 4 are sold for £500. The sale cost £400, so the profit is £100. The other 6 stay in Current with a cost of £600.

### Dividends and bonuses

A dividend or loyalty bonus is income on the shares that earned it:

- **It goes with the sale, and counts in the year of the sale.** Each sale takes its part the same way as its part of the cost, whatever year the income was paid in.
- **When it is paid after all shares are gone,** it belongs to the last sale if that was in the same calendar year. Otherwise it counts in the year it is paid, so an earlier year doesn't change.
- **On shares that are still held,** it waits until they are sold. Current shows it until then.
- **This rule is in one place,** `HoldingCalculator`. Transactions keep their own dates, so the rule can be changed without changing any data. The [Summary](#summary) counts dividends in the year they are paid.

Example: 10 shares cost £100, earn four dividends of £5 and are sold for £80. The sale profit is −£20, the income is £20 and the total is £0. When only 5 of them are sold, for £40, that sale has a cost of £50, a sale profit of −£10 and an income of £10.

### History

- History shows **approved sales with their approved cost and received amount**. The screen says how many sales still wait for approval, and how much income belongs to shares that are still held.
- Every line opens to show what it is made of. A year or company opens to its sales, and a sale opens to its buys, dividends, bonuses, company events and the sale itself. All of them have the same columns, so each level adds up to the line above it.
- **Total** is the sale profit + the income. **Percent** is the total ÷ the cost.
- **Charges** are the dealing fees, stamp duty and currency charges of the buys and the sale. They are for information, because the cost and the received amount already include them. Each trade stores one amount for all of them. A charge that a broker hides in its exchange rate is estimated, see [below](#hidden-currency-charges).
- A sale that needs a review keeps its approved cost and received amount, and is marked. Its details show the new figures.
- Approving stores no income. A dividend that is imported late can still change the income of a locked year, but not its sale profit.
- The groups are calculated from the date or the company, and not stored. Another way to group, such as UK tax years, is one more case in `HistoryGrouper`.

### Approving and locking

```mermaid
stateDiagram-v2
    [*] --> Suggested: sale found
    Suggested --> Approved: user approves
    Approved --> NeedsReview: a later change affects it
    NeedsReview --> Approved: user approves again
    Approved --> Suggested: user undoes it
```

- Suggestions are calculated and not stored. Approving stores the figures. A sale needs a review when the calculation no longer gives the stored figures.
- A buyout or write-off is a sale too. A write-off is approved separately in each account.
- An approved sale, or the event it comes from, can't be changed or deleted until the approval is undone.
- Sales are approved one at a time, all sales in a year, or all years. Sales with a warning are left out. Older sales of the same holding come first, also those from before a merger.
- A year can be locked once it is over, all its sales are approved, and every imported account and file kind is imported past 31 December. A company payment without an event also stops it, because its sale is missing. A locked year keeps its approved sale profit until the user unlocks it; a late import that affects it is flagged.
- Years are calendar years. Dates are stored, so a UK tax-year view can be added later.

### Current

- Current shows **what is held now**, by company or by account. A holding opens to its buys, dividends, bonuses and company events, with the same columns as History.
- **Value** is the shares × the last known price × the latest exchange rate. **Unrealised profit** is the value − the cost, **Total** adds the income, and **Percent** is the total ÷ the cost.
- **A holding without a price** counts in the cost and the income, but not in the value, the profit, the total or the percent. The screen says how many there are. A missing price is never shown as 0.
- **Plan to sell:** one target price for a holding in an account. Current shows the total at that price, before selling charges.
- **Share currency** is a second view, to compare with a broker that shows foreign shares in their own currency:

| | Pounds (normal) | Share currency |
|---|---|---|
| Cost of a foreign share | What was paid | Shares × the price of each buy, so without charges |
| Change in the share price | Yes | Yes |
| Change in the exchange rate | Yes, in the unrealised profit | No |
| Dividends and bonuses | Yes, in the income and the total | No |
| Percent | Total ÷ cost | Unrealised profit ÷ cost |

UK shares, accounts and the total stay in pounds there. "≈" marks a cost with an estimated price. A cost stays empty when the price of a buy isn't known in the currency of the shares, for example after a merger with a share in another currency.

### Summary

- Summary shows what the accounts are **worth now**, which is their shares and their cash, and their **total return**. It shows all accounts or one of them.
- **Total return** is everything the accounts earned: sale profit, unrealised profit, dividends, bonuses, interest and account fees (with taxes). It is always the worth now + taken out − paid in. **Percent** is the total return ÷ everything that was paid in.
- **Each amount counts in the year of its own date.** So a dividend counts in the year it is paid here, and in the year its shares are sold on History. Don't add the two together. The unrealised profit is only known for today, so it has its own line.
- **All sales count, approved or not,** because their money is already in the account.
- **Cash isn't stored.** It is the sum of all transactions of an account, so it should be the same as the cash the broker shows.
- **Shares without a price** count at what they cost. The screen says how many companies that are.
- **Charges** count in the year of the trade. They are for information, as on History.
- A company payment without an event is in the cash, but not in the return until the event is added. The screen shows a warning.

Example: £2,000 is paid in and £100 is taken out. The accounts are now worth £2,300, so the total return is £2,300 + £100 − £2,000 = £400, which is 20%.

### Reminders

A reminder is a note in the user's own words. It can have a company, a date, a plan and a comment about what was done.

- **To do** starts with the earliest date, so what is overdue comes first. Notes without a date come last. **Archive** has what is done, the latest date first.
- **Only the user moves a reminder to Archive.** One with a date in the past stays in To do as overdue, so it can't be missed.
- **Due soon** is today and the next 7 days. A date ends at midnight in the UK.
- **A date can be marked as a guess,** when the company hasn't confirmed it.
- **The plan** (sell, sell half, keep, wait, gamble or not decided) is only a label. Nothing is calculated from it, and it isn't the "plan to sell" price of Current.
- The menu shows how many are overdue or due soon. Current shows an icon beside a company with something to do.
- **To do shows the price now and the average price** of the shares that are still held, in all accounts together. The coloured % is the unrealised profit ÷ the cost, so without dividends. They are the same figures as in the share currency view of Current.
- A company can have several reminders. A reminder isn't for one account.

### Live prices

- Prices come from an `IPriceProvider`. The first one is **Yahoo Finance**: free and without a key, but unofficial. If it stops working, only this class has to be replaced.
- **Only names, ISINs, tickers and currencies are sent**, never shares, amounts or accounts.
- **Each company needs a ticker.** Broker files give only names, or tickers without the exchange. So the app searches for the ISIN or the name and suggests the main listing in the right currency, and the user confirms it once. Saving a ticker also saves the currency its price is in.
- **A price in another currency than expected is refused.** The same ticker can be another company at the provider.
- Opening Summary, Current, History or Reminders asks for new prices, and an open page asks again every 15 minutes. Prices checked in the last 15 minutes aren't asked again.
- **The last known price is saved.** It is shown when the provider doesn't answer, and marked as old after a week.
- **A price can be typed in**, for a fund or a delisted share that the provider doesn't have. It stays until the user changes it.

### Hidden currency charges

T2 takes its currency charge inside the exchange rate, and no file lists it. The app compares the broker's rate with the market rate of that day (the middle of the highest and the lowest rate) and shows the difference with "≈" below the charges.

- It is an **estimate for information only**. The cost and the profit don't use it, because the amounts paid already include the charge.
- The market moves during the day, so an estimate for one trade can be off. One below zero counts as 0.
- The rates of past days are asked once and saved. A trade on a day without a rate uses the last one before it.

## Real data and backups

- **Real files are imported into the development database until the user copies it to live** ([how](../live.md#copy-your-data-to-live-once)). After that, real data goes only into live. Tests always use made-up data in a throwaway database.
- The development database lives in a container volume. **Never delete or reset that volume**: files can be imported again, but approvals, manual entries and company events would be lost.
- [scripts/backup-dev-database.ps1](../../scripts/backup-dev-database.ps1) backs up the development database, and can restore a backup. Live has [its own backups](../live.md#back-up-every-night). Start the app first, then run `./scripts/backup-dev-database.ps1 -Folder <folder outside the repo>`.
- Back up the database before each import, before unlocking a year, and before a migration that changes existing tables. Keep a backup and the original broker files, encrypted, on another drive or in the cloud.

## Screens

| Screen | Contents |
|---|---|
| Accounts | Add and rename brokers and their accounts, and see the date each account is imported up to |
| Transactions | Free MUI data grid with filters. "Add" opens a form for manual entry. Correcting an imported row keeps the original values. |
| Import | Files, preview, decisions |
| Company events | List, add, delete, warnings, and the shares held in each account |
| Sales | Profit per sale and per year; approve, undo, and lock a year |
| History | Approved sales with their income and charges, grouped by year or by company. Opens down to each buy and dividend. Filters: year, account, company. |
| Current | What is held, at the last known price: value, unrealised profit, income, charges, plan to sell and days held. Grouped by company or by account, in pounds or in the currency of the shares. |
| Reminders | Notes with an optional company, date and plan, in two tabs: To do and Archive. Done asks what the user did. |
| Summary | What the accounts are worth, money paid in and taken out, and the total return. Per account, and per year with the sale profit, dividends, bonuses, interest, account fees and charges. |

Summary, History and Current share a `GroupedTable` component built on the free MUI `Table`. The API does all calculations; React only displays them.

## Not planned now

Company news, price alerts, phone alerts, broker APIs, watch lists, pensions and tax reports.
