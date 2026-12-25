import { useQuery } from '@tanstack/react-query';
import { authClient } from '../../../api/apiClient';
import { isUnauthorized } from '../../../api/isUnauthorized';

export const CURRENT_USER_KEY = ['auth', 'currentUser'];

/** The signed-in user, or null when signed out. */
export function useCurrentUser() {
  return useQuery({
    queryKey: CURRENT_USER_KEY,
    queryFn: async ({ signal }) => {
      try {
        return await authClient.getCurrentUser(signal);
      } catch (error) {
        // Signed out is a normal answer here, not a failure.
        if (isUnauthorized(error)) {
          return null;
        }
        throw error;
      }
    },
  });
}
