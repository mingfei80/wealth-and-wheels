import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type { PaymentType, SortDirection } from '../../../api/generated/client';

export interface PaymentFilters {
  spendingAccountId?: string;
  /** A part of the description or the shop name. */
  search?: string;
  fromDate?: string;
  toDate?: string;
  type?: PaymentType;
  categoryId?: string;
  /** Spending without a category. */
  isToSort?: boolean;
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
        query.type,
        query.categoryId,
        query.isToSort,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}

/** One page of shops with spending to sort, and the totals of all pages. */
export function usePaymentsToSort(
  page: number,
  pageSize: number,
  sortBy?: string,
  sortDirection?: SortDirection,
) {
  return useQuery({
    queryKey: ['expenses', 'to-sort', page, pageSize, sortBy, sortDirection],
    queryFn: ({ signal }) =>
      expensesClient.getPaymentsToSort(page, pageSize, sortBy, sortDirection, signal),
    placeholderData: keepPreviousData,
  });
}
