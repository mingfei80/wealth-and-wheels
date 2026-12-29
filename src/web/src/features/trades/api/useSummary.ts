import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';

/** What one account, or all of them together, is worth and earned. */
export function useSummary(accountId?: string) {
  return useQuery({
    queryKey: ['trades', 'summary', accountId],
    queryFn: ({ signal }) => tradesClient.getSummary(accountId, signal),
    placeholderData: keepPreviousData,
  });
}
