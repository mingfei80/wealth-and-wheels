import { useQuery } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';

export const SPENDING_ACCOUNTS_KEY = ['expenses', 'accounts'];

// The API's largest page. Nobody has 100 accounts, so the screens need no paging.
const PAGE_SIZE = 100;

/** Cards, bank accounts, wallets and cash, sorted by name. */
export function useSpendingAccounts() {
  return useQuery({
    queryKey: SPENDING_ACCOUNTS_KEY,
    queryFn: async ({ signal }) =>
      (await expensesClient.getSpendingAccounts(1, PAGE_SIZE, undefined, undefined, signal)).items,
  });
}
