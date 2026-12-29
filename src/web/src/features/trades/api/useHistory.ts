import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { HistoryGrouping } from '../../../api/generated/client';

export interface HistoryFilters {
  groupBy: HistoryGrouping;
  year?: number;
  accountId?: string;
  securityId?: string;
}

interface HistoryQuery extends HistoryFilters {
  /** Starts at 1. */
  page: number;
  pageSize: number;
}

/** One page of groups with their approved sales, and the total of all pages. */
export function useHistory(query: HistoryQuery) {
  return useQuery({
    queryKey: ['trades', 'history', query],
    queryFn: ({ signal }) =>
      tradesClient.getHistory(
        query.page,
        query.pageSize,
        undefined,
        undefined,
        query.groupBy,
        query.year,
        query.accountId,
        query.securityId,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}
