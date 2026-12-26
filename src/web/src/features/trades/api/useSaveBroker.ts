import { useMutation, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { CreateBrokerRequest } from '../../../api/generated/client';
import { BROKERS_KEY } from './useBrokers';

/** Changes the broker with this id, or adds a new one when there is no id. */
export function useSaveBroker(id?: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateBrokerRequest) =>
      id ? tradesClient.updateBroker(id, request) : tradesClient.createBroker(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: BROKERS_KEY }),
  });
}
