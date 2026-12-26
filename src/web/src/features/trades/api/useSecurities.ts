import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';

export const SECURITIES_KEY = ['trades', 'securities'];

const PAGE_SIZE = 20;

/** The first companies and funds that match the search text. */
export function useSecurities(search: string) {
  return useQuery({
    queryKey: [...SECURITIES_KEY, search],
    queryFn: async ({ signal }) =>
      (await tradesClient.getSecurities(1, PAGE_SIZE, undefined, undefined, search, signal)).items,
    placeholderData: keepPreviousData,
  });
}
