import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { PriceChoice } from '../../../api/generated/client';

const REFRESH_MS = 15 * 60 * 1000;

/**
 * Gets new prices when the page opens, and every 15 minutes while it stays open. This also adds the exchange rates that
 * the estimated charges need. The pages show the saved prices until it is done, or when it fails.
 */
export function useRefreshPrices() {
  const queryClient = useQueryClient();

  return useQuery({
    queryKey: ['trades', 'price-refresh'],
    queryFn: async ({ signal }) => {
      await tradesClient.refreshPrices(signal);
      void queryClient.invalidateQueries({ queryKey: ['trades', 'summary'] });
      void queryClient.invalidateQueries({ queryKey: ['trades', 'current'] });
      void queryClient.invalidateQueries({ queryKey: ['trades', 'history'] });
      void queryClient.invalidateQueries({ queryKey: ['trades', 'reminders'] });
      return new Date();
    },
    staleTime: REFRESH_MS,
    refetchInterval: REFRESH_MS,
    retry: false,
  });
}

/** Searches the tickers of several companies at once. The results are in the same order. */
export function useTickerSuggestions(securityIds: string[]) {
  return useQueries({
    queries: securityIds.map((id) => ({
      queryKey: ['tickers', id],
      queryFn: ({ signal }: { signal: AbortSignal }) => tradesClient.suggestTickers(id, signal),
      staleTime: REFRESH_MS,
    })),
  });
}

/** Saves tickers and typed-in prices. Returns the companies whose ticker isn't known. */
export function useSavePrices() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (prices: PriceChoice[]) =>
      (await tradesClient.savePrices({ prices })).unknownTickers,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades'] }),
  });
}
