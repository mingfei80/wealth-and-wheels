import { useMutation, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { CreateSecurityRequest } from '../../../api/generated/client';
import { SECURITIES_KEY } from './useSecurities';

/** Adds a company or fund, and returns it. */
export function useCreateSecurity() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateSecurityRequest) => tradesClient.createSecurity(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: SECURITIES_KEY }),
  });
}
