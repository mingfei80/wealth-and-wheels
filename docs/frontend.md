# Frontend

## Structure

The structure is based on feature folders, following [bulletproof-react](references.md):

```
src/web/src/
  app/              # router, providers (theme, react-query, auth), AppShell layout
  api/generated/    # NSwag output; never edit by hand
  components/       # shared, feature-agnostic UI
  features/
    auth/           # login page, ProtectedRoute, useCurrentUser / useLogin / useLogout
    trades/
      api/          # react-query hooks wrapping the generated client
      components/   # SummaryPage.tsx, HistoryTable.tsx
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
| Row grouping | The API returns pre-grouped data, or use a grid per group or an accordion. Summary, History, Current, Month and Year use the `GroupedTable` component, a free `Table` with rows that open to show more rows. |
| Excel export | Use the free built-in CSV export. |
| Column pinning, tree data | Not needed. Redesign the view if you're tempted. |

**Enforcement:**

- ESLint `no-restricted-imports` blocks `@mui/x-*-pro*` and `@mui/x-*-premium*`.
- A CI step fails if `package.json` lists any of these packages.

## Generated API client

The TypeScript client is generated from the API, so the two can't drift apart:

1. `dotnet build` writes `src/web/src/api/generated/openapi.json`. The running API has no OpenAPI endpoint.
2. `npm run generate:api` turns it into `client.ts` with NSwag ([src/web/nswag.json](../src/web/nswag.json)). There is one client per endpoint tag, for example `AuthClient`.
3. Commit both files. CI regenerates them and fails if they differ.

The `<summary>` of a request or response is copied into `openapi.json`. The API sorts its endpoints and uses one kind of line ending there, so the file is the same on Windows and in CI (Linux).

Import the ready-made clients from `src/api/apiClient.ts`, and wrap calls in react-query hooks. A failed call always throws `ApiException`, which has the HTTP `status` and, when the API sent one, the problem details in `result`.

## Signed-in user

- `useCurrentUser()` returns the signed-in user, or `null` when signed out. It is the only source of truth; nothing is kept in local storage.
- Put pages inside `ProtectedRoute` in `App.tsx`. It sends signed-out users to `/login`, and back to their page after signing in. This only decides what to show: the API enforces access.
- Signing out reloads the page, which clears all cached data, so the next person never sees the previous user's data.

## Running in development

Aspire starts the Vite dev server (`AddViteApp` in the AppHost) and runs `npm install` first. Vite forwards every `/api` request to the API, so the browser only ever talks to one origin. That keeps the auth cookie's `SameSite=Strict` setting working without loosening it. The forwarding is development-only; it is set up in [src/web/vite.config.ts](../src/web/vite.config.ts).

## Running outside development

The API serves the built web app. Build it first, because `dotnet publish` copies `src/web/dist` into the `wwwroot` folder of the published app, and stops if it isn't there:

```bash
npm run build    # in src/web
dotnet publish src/WealthAndWheels.Api --configuration Release --output <folder outside the repo>
```

- Every address that isn't a file or under `/api` opens `index.html`, and the router in the web app shows the right page.
- Browsers check for a new `index.html` each time, so a new version shows after a refresh. They keep the files in `assets/`, whose names change with their content.

## Layout

The app shell ([src/web/src/app/AppShell.tsx](../src/web/src/app/AppShell.tsx)) follows MUI's responsive drawer layout: a top bar, side navigation that is always visible on larger screens and slides in on small ones, and the page content. It only uses components from the allowed list above. The theme follows the system's light or dark setting.

The top bar always shows which data is in use: **Development** (orange) from the Vite dev server, or **Live** (green) from the built web app.

## Money display

- Format with `Intl.NumberFormat` using the amount's currency code.
- GBP is the reporting currency. Native-currency amounts (for example USD) are shown alongside. Only the share currency view of Current shows them instead, and only when the user picks it.
- Positive P/L is shown in green and negative in red. The sign is always shown as well, so colour is never the only signal.
