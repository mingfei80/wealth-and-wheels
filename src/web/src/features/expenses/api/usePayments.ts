import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type { SortDirection } from '../../../api/generated/client';

export interface PaymentFilters {
  spendingAccountId?: string;
  /** A part of the description. */
  search?: string;
  fromDate?: string;
  toDate?: string;
}

interface PaymentsQuery extends PaymentFilters {
  /** Starts at 1. */
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDirection?: SortDirection;
}

/** One page of payments, and the totals of all pages. Shows the previous page while the next one loads. */
export function usePayments(query: PaymentsQuery) {
  return useQuery({
    queryKey: ['expenses', 'payments', query],
    queryFn: ({ signal }) =>
      expensesClient.getPayments(
        query.page,
        query.pageSize,
        query.sortBy,
        query.sortDirection,
        query.spendingAccountId,
        query.search,
        query.fromDate,
        query.toDate,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}
