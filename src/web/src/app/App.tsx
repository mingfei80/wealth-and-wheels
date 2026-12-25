import CssBaseline from '@mui/material/CssBaseline';
import { ThemeProvider } from '@mui/material/styles';
import { QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import { ExpensesPage } from '../features/expenses/components/ExpensesPage';
import { TradesPage } from '../features/trades/components/TradesPage';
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
            <Route element={<AppShell />}>
              <Route path="trades" element={<TradesPage />} />
              <Route path="expenses" element={<ExpensesPage />} />
              <Route path="*" element={<Navigate to="/trades" replace />} />
            </Route>
          </Routes>
        </BrowserRouter>
      </QueryClientProvider>
    </ThemeProvider>
  );
}
