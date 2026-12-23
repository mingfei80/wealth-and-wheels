# Module 1: Trades (realized and unrealized P/L)

> **Draft.** This module is not planned yet. Requirements are confirmed in its own planning step after roadmap step 06 (see [../roadmap.md](../roadmap.md)).

## Goal

Record every buy and sell. For closed trades, show **realized** P/L. For open positions, fetch a live price and show **unrealized** P/L.

Holdings span UK (LSE) and US markets, including investment trusts and funds. **GBP is the reporting currency**, and the native currency is shown too (for example, a US stock's USD P/L).

## Entity

`TradeRecord : IUserOwned`

| Field | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `UserId` | `string` | Set automatically; filtered globally |
| `Ticker` | `string` | Provider symbol, e.g. `AAPL`, `SMT.L` |
| `Currency` | `string` (ISO 4217) | Trade currency: `GBP` or `USD`. **Prices are stored in major units** (pounds, not pence). |
| `Quantity` | `decimal` | Fractional shares allowed |
| `BuyPrice` | `decimal` | Per share, in `Currency` |
| `BuyDate` | `DateOnly` | |
| `BuyFxRateToGbp` | `decimal` | 1 unit of `Currency` in GBP on `BuyDate`. Exactly 1 when `Currency` is GBP. |
| `Fees` | `decimal` | Optional, in `Currency` |
| `SellPrice` | `decimal?` | `null` means the position is still open |
| `SellDate` | `DateOnly?` | |
| `SellFxRateToGbp` | `decimal?` | |

A partial sale is recorded by splitting the lot into a sold record and an open record.

## P/L rules

Native currency:

- Realized: `(SellPrice − BuyPrice) × Quantity − Fees`
- Unrealized: `(CurrentPrice − BuyPrice) × Quantity − Fees`

GBP:

- Cost in GBP: `BuyPrice × Quantity × BuyFxRateToGbp`
- Value in GBP: `Price × Quantity × FxRateToGbp` (the sell FX rate, or today's rate)
- **P/L in GBP:** `Value in GBP − Cost in GBP − Fees in GBP`

The GBP P/L is split into two parts so the effect of currency moves on US holdings is visible:

- **Price effect:** `(Price − BuyPrice) × Quantity × BuyFxRateToGbp`
- **FX effect:** `Price × Quantity × (FxRateToGbp − BuyFxRateToGbp)`

Totals are calculated **in the API**: the free DataGrid has no aggregation (see [../frontend.md](../frontend.md)).

## Price provider

```csharp
public interface IPriceProvider
{
    Task<Quote?> GetQuoteAsync(string ticker, CancellationToken cancellationToken);
    Task<decimal?> GetFxRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken);
}
public sealed record Quote(string Ticker, decimal Price, string Currency, DateTimeOffset AsOf);
```

- **First implementation: Yahoo Finance.** It needs no API key and covers LSE (`.L` suffix), US tickers and FX pairs (`GBPUSD=X`). It's an unofficial API and may break, so it stays behind the interface and can be swapped out.
- **Pence trap.** LSE quotes are usually in **GBp / GBX (pence)**. The provider must convert GBp to GBP by dividing by 100 and return `Currency = "GBP"`. A unit test covers this.
- **Caching:** `IMemoryCache`, about 5–15 minutes per ticker during market hours. Calls go through `Microsoft.Extensions.Http.Resilience` (retry and timeout).
- If a quote isn't available, show the last known price with its `AsOf` time. If there is none, show "price unavailable". Never show 0.
- **Later:** an ISIN-based fallback for OEIC / unit-trust funds that Yahoo doesn't cover.

## Planned slices

`CreateTrade`, `UpdateTrade`, `DeleteTrade`, `SellTrade`, `GetTrades` (paged), `GetPortfolioSummary` (totals: native and GBP, price and FX effect).
