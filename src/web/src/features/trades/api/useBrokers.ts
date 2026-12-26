import { useQuery } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';

export const BROKERS_KEY = ['trades', 'brokers'];

// The API's largest page. Nobody has 100 brokers, so the screen needs no paging.
const PAGE_SIZE = 100;

/** Brokers with their accounts, sorted by code. */
export function useBrokers() {
  return useQuery({
    queryKey: BROKERS_KEY,
    queryFn: async ({ signal }) =>
      (await tradesClient.getBrokers(1, PAGE_SIZE, undefined, undefined, signal)).items,
  });
}
