import { useMutation } from '@tanstack/react-query';
import { authClient } from '../../../api/apiClient';
import { isUnauthorized } from '../../../api/isUnauthorized';

export function useLogout() {
  return useMutation({
    mutationFn: async () => {
      try {
        await authClient.logout();
      } catch (error) {
        // The session had already expired, so the user is signed out anyway.
        if (!isUnauthorized(error)) {
          throw error;
        }
      }
    },
    // A full page load drops everything cached in memory, so the next person never sees this user's data.
    onSuccess: () => {
      window.location.assign('/login');
    },
  });
}
