import { useMutation, useQueryClient } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type { SpendingAccountRequest } from '../../../api/generated/client';
import { SPENDING_ACCOUNTS_KEY } from './useSpendingAccounts';

/** Changes the account with this id, or adds a new one when there is no id. */
export function useSaveSpendingAccount(id?: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: SpendingAccountRequest) =>
      id
        ? expensesClient.updateSpendingAccount(id, request)
        : expensesClient.createSpendingAccount(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: SPENDING_ACCOUNTS_KEY }),
  });
}
