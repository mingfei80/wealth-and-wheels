import CssBaseline from '@mui/material/CssBaseline';
import { ThemeProvider } from '@mui/material/styles';
import { QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import { LoginPage } from '../features/auth/components/LoginPage';
import { ProtectedRoute } from '../features/auth/components/ProtectedRoute';
import { CategoriesPage } from '../features/expenses/components/CategoriesPage';
import { MonthPage } from '../features/expenses/components/MonthPage';
import { PaymentsPage } from '../features/expenses/components/PaymentsPage';
import { ShopRulesPage } from '../features/expenses/components/ShopRulesPage';
import { SpendingAccountsPage } from '../features/expenses/components/SpendingAccountsPage';
import { StatementImportPage } from '../features/expenses/components/StatementImportPage';
import { ToSortPage } from '../features/expenses/components/ToSortPage';
import { YearPage } from '../features/expenses/components/YearPage';
import { AccountsPage } from '../features/trades/components/AccountsPage';
import { CompaniesPage } from '../features/trades/components/CompaniesPage';
import { CompanyEventsPage } from '../features/trades/components/CompanyEventsPage';
import { CurrentPage } from '../features/trades/components/CurrentPage';
import { HistoryPage } from '../features/trades/components/HistoryPage';
import { ImportPage } from '../features/trades/components/ImportPage';
import { RemindersPage } from '../features/trades/components/RemindersPage';
import { SalesPage } from '../features/trades/components/SalesPage';
import { SummaryPage } from '../features/trades/components/SummaryPage';
import { TransactionsPage } from '../features/trades/components/TransactionsPage';
import { AppShell } from './AppShell';
import { queryClient } from './queryClient';
import { theme } from './theme';

export function App() {
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <Routes>
            <Route path="login" element={<LoginPage />} />
            <Route element={<ProtectedRoute />}>
              <Route element={<AppShell />}>
                <Route path="trades" element={<SummaryPage />} />
                <Route path="trades/current" element={<CurrentPage />} />
                <Route path="trades/reminders" element={<RemindersPage />} />
                <Route path="trades/transactions" element={<TransactionsPage />} />
                <Route path="trades/sales" element={<SalesPage />} />
                <Route path="trades/history" element={<HistoryPage />} />
                <Route path="trades/import" element={<ImportPage />} />
                <Route path="trades/companies" element={<CompaniesPage />} />
                <Route path="trades/company-events" element={<CompanyEventsPage />} />
                <Route path="trades/accounts" element={<AccountsPage />} />
                <Route path="expenses/month" element={<MonthPage />} />
                <Route path="expenses/year" element={<YearPage />} />
                <Route path="expenses/payments" element={<PaymentsPage />} />
                <Route path="expenses/to-sort" element={<ToSortPage />} />
                <Route path="expenses/categories" element={<CategoriesPage />} />
                <Route path="expenses/shop-rules" element={<ShopRulesPage />} />
                <Route path="expenses/import" element={<StatementImportPage />} />
                <Route path="expenses/accounts" element={<SpendingAccountsPage />} />
                <Route path="*" element={<Navigate to="/trades" replace />} />
              </Route>
            </Route>
          </Routes>
        </BrowserRouter>
      </QueryClientProvider>
    </ThemeProvider>
  );
}
