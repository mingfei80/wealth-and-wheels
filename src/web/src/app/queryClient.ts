import { QueryClient } from '@tanstack/react-query';
import { ApiException } from '../api/generated/client';

const MAX_RETRIES = 2;

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // Retrying won't fix a 4xx (signed out, not found, invalid); only retry server and network errors.
      retry: (failureCount, error) =>
        !(ApiException.isApiException(error) && error.status < 500) && failureCount < MAX_RETRIES,
    },
  },
});
