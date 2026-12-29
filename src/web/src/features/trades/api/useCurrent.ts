import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { CurrentGrouping, SaveSellPlanRequest } from '../../../api/generated/client';

export interface CurrentFilters {
  groupBy: CurrentGrouping;
  accountId?: string;
}

interface CurrentQuery extends CurrentFilters {
  /** Starts at 1. */
  page: number;
  pageSize: number;
}

/** One page of what is held now, at the last known prices, and the total of all pages. */
export function useCurrent(query: CurrentQuery) {
  return useQuery({
    queryKey: ['trades', 'current', query],
    queryFn: ({ signal }) =>
      tradesClient.getCurrent(
        query.page,
        query.pageSize,
        undefined,
        undefined,
        query.groupBy,
        query.accountId,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}

/** Saves the price at which the user would sell a holding, or removes it when there is no target price. */
export function useSaveSellPlan() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: SaveSellPlanRequest) => tradesClient.saveSellPlan(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades', 'current'] }),
  });
}
