import { useMutation, useQueryClient } from '@tanstack/react-query';
import { authClient } from '../../../api/apiClient';
import type { LoginRequest } from '../../../api/generated/client';
import { CURRENT_USER_KEY } from './useCurrentUser';

export function useLogin() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: LoginRequest) => authClient.login(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CURRENT_USER_KEY }),
  });
}
