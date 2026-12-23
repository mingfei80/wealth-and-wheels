# Frontend

## Structure

The structure is based on feature folders, following [bulletproof-react](references.md):

```
src/web/src/
  app/              # router, providers (theme, react-query, auth), AppShell layout
  api/generated/    # NSwag output; never edit by hand
  components/       # shared, feature-agnostic UI
  features/
    auth/           # login page, useAuth, ProtectedRoute
    trades/
      api/          # react-query hooks wrapping the generated client
      components/   # TradeTable.tsx, PnlSummary.tsx
      hooks/
    expenses/
    vehicles/
  lib/              # small utilities (formatting money and dates)
```

- A feature imports only from `components/`, `lib/`, `api/` and itself. It never imports from another feature.
- All server calls go through the generated client and react-query hooks.

## Material UI: free packages only

The project uses **only MIT-licensed MUI packages**:

| Package | Use |
|---|---|
| `@mui/material`, `@emotion/react`, `@emotion/styled` | Core components and theme |
| `@mui/icons-material` | Icons |
| `@mui/x-data-grid` | Tables: sorting, filtering, pagination, editing |
| `@mui/x-charts` | Charts (P/L over time, spending by category) |
| `@mui/x-date-pickers` | Date inputs |

**Forbidden:** `@mui/x-data-grid-pro`, `@mui/x-data-grid-premium`, any other `*-pro` / `*-premium` package, and anything that needs `LicenseInfo.setLicenseKey`.

Some features are paid-only in MUI X. Here's what we do instead:

| Paid feature | What we do instead |
|---|---|
| Aggregation / summary rows | The API returns totals. Show them in summary cards or a custom grid footer (`slots.footer`). |
| Row grouping | The API returns pre-grouped data, or use a grid per group or an accordion. |
| Excel export | Use the free built-in CSV export. |
| Column pinning, tree data | Not needed. Redesign the view if you're tempted. |

**Enforcement:**

- ESLint `no-restricted-imports` blocks `@mui/x-*-pro*` and `@mui/x-*-premium*`.
- A CI step fails if `package.json` lists any of these packages.

Both are added in the web skeleton PR.

## Layout

The app shell (side navigation drawer, top bar, content area) is adapted from the free MUI dashboard template. It only uses components from the allowed list above.

## Money display

- Format with `Intl.NumberFormat` using the amount's currency code.
- GBP is the reporting currency. Native-currency amounts (for example USD) are shown alongside, never instead.
- Positive P/L is shown in green and negative in red. The sign is always shown as well, so colour is never the only signal.
