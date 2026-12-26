import { useMutation, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { UpdateAccountRequest } from '../../../api/generated/client';
import { BROKERS_KEY } from './useBrokers';

/** Changes the account with this id, or adds a new one to the broker when there is no id. */
export function useSaveAccount(brokerId: string, id?: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: UpdateAccountRequest) =>
      id
        ? tradesClient.updateAccount(id, request)
        : tradesClient.createAccount({ ...request, brokerId }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: BROKERS_KEY }),
  });
}
