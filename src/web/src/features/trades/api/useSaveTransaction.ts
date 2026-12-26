import { useMutation, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { CreateTransactionRequest } from '../../../api/generated/client';
import { TRANSACTIONS_KEY } from './useTransactions';

/** Changes the transaction with this id, or adds a new one when there is no id. */
export function useSaveTransaction(id?: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateTransactionRequest) =>
      id ? tradesClient.updateTransaction(id, request) : tradesClient.createTransaction(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: TRANSACTIONS_KEY }),
  });
}
