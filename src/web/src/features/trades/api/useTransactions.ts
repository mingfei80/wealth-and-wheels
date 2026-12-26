import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { SortDirection, TransactionType } from '../../../api/generated/client';

export const TRANSACTIONS_KEY = ['trades', 'transactions'];

export interface TransactionFilters {
  accountId?: string;
  securityId?: string;
  type?: TransactionType;
  fromDate?: string;
  toDate?: string;
}

interface TransactionsQuery extends TransactionFilters {
  /** Starts at 1. */
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDirection?: SortDirection;
}

/** One page of transactions. Shows the previous page while the next one loads. */
export function useTransactions(query: TransactionsQuery) {
  return useQuery({
    queryKey: [...TRANSACTIONS_KEY, query],
    queryFn: ({ signal }) =>
      tradesClient.getTransactions(
        query.page,
        query.pageSize,
        query.sortBy,
        query.sortDirection,
        query.accountId,
        query.securityId,
        query.type,
        query.fromDate,
        query.toDate,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}
