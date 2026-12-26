import { useMutation, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { CreateTransactionRequest } from '../../../api/generated/client';
import { TRANSACTIONS_KEY } from './useTransactions';

export function useCreateTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateTransactionRequest) => tradesClient.createTransaction(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: TRANSACTIONS_KEY }),
  });
}
