# Module 2: Expenses

> **Being built.** So far: the Accounts screen, the Import screen for E1, E2 and E3 files, the Month and Year screens, the Payments screen, the To sort screen, the Categories screen and the Shop rules screen. Steps: [../roadmap.md](../roadmap.md#module-2-expenses). Tables: [expenses-database.md](expenses-database.md).

## Goal

Replace a hand-kept spreadsheet and show where the money goes, month by month. Import statements, give each payment a category, and show:

- **Month:** each group and category with its total, then the shops in it, then the payments. Next to it, [a usual month](#a-usual-month).
- **Year:** categories by month, with the total and the average of a month. A month opens the Month screen.
- **To sort:** payments without a category yet.
- **Payments:** every payment with its shop, type and category, to search and to check against the statements. Its totals are of the payments shown, of any type.

GBP is the reporting currency. All examples here are made up.

## How it works

```mermaid
flowchart LR
    F[Statement file] --> P[Preview]
    M[Simple file: older years, cash] --> T[(Payments)]
    P -->|new rows| T
    P -->|already saved| X[Skipped]
    T --> R[Shop rules give a type and category]
    R -->|shop known| V[Month and Year]
    R -->|shop unknown| S[To sort]
    S -->|user chooses, a rule is saved| V
    O[Order file: gift cards, marketplace] -->|adds the shop or product name| T
```

## Rules

### Count each pound once

This is the most important rule. A wrong category is easy to fix, but a payment counted twice makes every total wrong.

- **Payments are the only rows that are added up.** They come from bank, card and wallet files, and later from our own simple file (E0).
- **Orders are details.** Gift card and marketplace orders are linked to a payment and add a shop or product name. Their amounts are never added to a total, even when no payment is found for them.
- **Every payment has a type**, and only `Spending` counts and has a category:

| Type | Used for |
|---|---|
| `Spending` | Money that leaves the household, including money given to family. A refund is negative spending in the same category. |
| `MoneyIn` | Salary, interest, benefits, sales. |
| `Moved` | Between the user's own accounts: paying off a card, topping up a wallet. Also a payment made for someone who pays it back, and the payback. |
| `Investment` | Money sent to or from a broker. The Trades module shows what happens to it. |
| `Betting` | Stays in the list, outside every total. |

- **Wallets:** the wallet's own file shows what was bought, so a bank payment to the wallet is `Moved`. If the wallet charged a card and its file doesn't list the payment, the card row counts instead.
- **Cash:** a withdrawal is `Spending` in the category Cash. There is no screen to type cash payments. Later, they can come from our own simple file (E0). They then get their own category and are taken off that amount, so only the unexplained rest stays in Cash.

### Gift cards and marketplace orders

- **A gift card counts on the day it is bought**, at the price paid, not its face value. Using it in the shop never reaches a statement, so it can't count twice.
- **A marketplace order can have several payments**, for example part wallet and part card. Each payment counts once, and all of them show the product name.
- **Matching** uses the order number when the statement has one. Otherwise it uses the date and amount.
- If the payments found are less than the order total, the rest is shown as "paid another way", for example with money from the user's own sales. It isn't counted, because it never left a bank, card or wallet.

Example:

| Order | Counted | Detail only |
|---|---|---|
| £50 gift card for Shop A | £47.50 on a card | Shop A, face value £50 |
| Lamp, £40 | £25 on the wallet | Lamp, total £40, £15 paid another way |

### Groups and categories

Categories say what the money was for, not where it was spent. Each belongs to one group. These are the defaults:

| Group | Categories |
|---|---|
| Home | Mortgage, Council tax, Energy & water, Property charges, Insurance, Phone, broadband & subscriptions, Home & DIY |
| Food | Groceries, Eating out |
| Getting around | Fuel, Car costs, Train, bus & parking |
| Personal | Clothes & shoes, Health, Beauty & hair, Online shopping |
| Family & fun | Kids & school, Money to family, Days out, Holidays |
| Other | Cash, Bank fees & interest, Everything else |

- The user starts with this list, added once on request. An app update never changes it.
- The user can add, rename, move and join categories. Old payments follow. Joining moves the payments and shop rules of one category to the other.
- Only an empty group can be deleted. A category is never deleted, only joined, so no payment loses its category.
- "To sort" is a waiting list, not a category. Its total is always shown, so nothing is hidden.

### Shop rules

A rule says: if the description contains this text, show this shop name, type and category.

| Contains | Shop | Category |
|---|---|---|
| `SHOP A PETROL` | Shop A fuel | Fuel |
| `SHOP A` | Shop A | Groceries |

- **The text that comes first in the description wins**, because statements print the shop before the place. So `ATM SHOP A` is a cash machine if there is a rule for `ATM`. If two texts start at the same place, the longer one wins: `SHOP A PETROL` beats `SHOP A`.
- Capitals don't matter. A text must be at the start of a word, and a text of up to 3 letters must be a whole word. Otherwise `INN` would also find `DINNER` and `INNER`.
- A rule can have no shop name, for a general word such as `PARKING`. The payment then shows its description.
- A rule for spending needs a category; the other types have none. Its text needs at least 2 letters or digits, so that one rule can't take every payment.
- An import sorts its new payments with the rules. **Adding, changing or deleting a rule sorts all saved payments again**, old and new. Without a rule that fits, a payment goes back to To sort.
- **A choice made by hand on one payment is never overwritten.** It is for a one-off payment, such as something bought for a friend who pays it back: the type is then `Moved`. The user can add a note, and can give the payment back to the rules.
- Rules are the user's own data. They stay in the database and are never committed.

**To sort shows each shop once**, not each payment. Choosing a category there saves a rule, which sorts all its payments.

- The suggested text for the rule is the start of the description, up to the first word with a number: `SHOP A` for `SHOP A 123 TOWN`. All payments that this rule would sort are in one row. The same text is the suggested shop name. The user can change both.
- The category in the file can give a suggestion, but only if at least 3 of 4 shops with that category in the file have the same category in the app, and at least 2 shops. Otherwise there is none: no suggestion is better than a wrong one.

**Many rules can be loaded from a CSV file**, with a preview first. Its columns are `Contains`, `Shop`, `Type` and `Category`; other columns, such as notes, are ignored.

- The type is `Spending`, `Money in`, `Moved`, `Investment` or `Betting`. The category is the name of one the user has.
- A row with a new text adds a rule. If the text already has a rule, the file wins. Rules that aren't in the file stay as they are, so the same file can be loaded again.
- A row without a type is skipped. A row with a mistake, such as an unknown category, is shown with the reason and isn't saved; the other rows are.

### A usual month

- A payment counts in the month of its own date, not in the month in which the card bill is paid.
- **The usual amount is the average of the 12 months before.** With less history, it is the average of the months there are, from the first payment on. A month without payments in a category counts as zero.
- It is shown for groups, categories and the total, not for a shop or a payment.
- A category without payments this month is still shown if it has a usual amount, so that every column adds up.
- "To sort" has its own line, so nothing is hidden. `MoneyIn` is shown for information, outside the total.

### Accounts and privacy

- Each account has a file format with a code (`E1`, `E2`, ...), and a private name typed in the app. Cash has no file format.
- **Never name a bank, card or wallet provider in this repo.** Use the codes, as Trades does for brokers.
- Never commit real shop rules, statements or amounts. Test files are made-up text inside the test code.
- Readers take only the columns they need, so the addresses and other details in a file are never stored. The description stays as printed, because the shop rules need it. For a bank transfer, it can be a person's name.
- File names are not stored.

### Importing

It works like [Trades](trades.md#importing): choose files, see a preview, then save.

- **The preview shows every row of a file** as new, already saved, too early (see [Older years](#older-years)) or a problem. Only new rows are saved.
- **An import never changes a saved payment.** If a file has another date or amount for the same reference, the row is shown as a problem.
- **Repeats** are found by the reference, if every payment in the format has its own. Other rows are compared by date, description and amount, and counted, because two equal payments on one day can both be real.
- **Overlap is safe; gaps are not.** The import warns when no file covers some days. Name E1 and E3 files by the dates that were asked for, such as `2025-01-01 till 2025-12-31.csv`, so gaps can be found.
- **A file is complete only up to 7 days before it was downloaded,** because a card payment can reach the list up to a week after it was made. The next file must start by the day after that date, which the screen shows for each account. An E2 file doesn't state its first day, so it can start up to a week later. After more weeks without payments, put its dates in the name too, as for E1 and E3.
- **A balance must add up.** E4 and E5 files print the balance after each row. If one doesn't follow from the row before, a row is missing or was changed, and the whole file is refused.
- The app doesn't compare a card bill with its statement. Both are `Moved`, so a difference never changes the spending.
- Files are sent as JSON, as in Trades, with the day each file was last changed. For a download, that is the day it was made.

| Format | Kind | Watch out for |
|---|---|---|
| E1 | Credit card | Use the detailed CSV export: it has a unique reference, a town and a category. |
| E2 | Credit card | Only the newer layout is read. It has no reference, and the bank empties its type column after some months, so the type isn't read. A file covers the days on which payments cleared, up to the date in its name. A file for an open statement overlaps the next one. |
| E3 | Bank account | No reference and no balance. Keep the transaction type: the text doesn't always show that a row is a cash withdrawal. A description can hold a comma without quotes. |
| E4 | Wallet | Use the export of all activity. It has a reference and a balance. Rows that don't change the balance are skipped, and so is money on hold, which always comes back. A foreign payment uses its GBP conversion row, with the name from the payment it belongs to. A move from or to the bank has no name, so its type is the description. |
| E5 | Bank account | Has a balance after each row, no reference, and some lines above the columns with the account number. Those are never read. Name these files by their dates, like E1 and E3. |
| E0 | Our own simple CSV | Date, description, amount and an optional category. For the older years. |

PDF statements and old workbooks are converted once, by a script outside the app, and checked against their printed totals. The app reads CSV and Excel files only. An E2 PDF also prints the town after the shop name. Keep only the name, cut at 22 characters as in the CSV file, or the same payment looks new.

### Older years

- Detailed statements start on **1 January 2025**.
- Earlier years come **only from the old workbooks**, never also from bank files, or payments would count twice. So an import skips older rows, also when a statement crosses the year.
- Old categories move to the new ones by a fixed list. Mixed ones are decided by the shop rules.

## Not in this module

- Vehicle running costs in detail: see [vehicles.md](vehicles.md).
- Results of betting: the payments are kept, but nothing is calculated.
- Accounts in other currencies.
