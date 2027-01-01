import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';

/** The spending of a month, such as "2025-03". Without one, it is the last month with payments. */
export function useMonth(month?: string) {
  return useQuery({
    queryKey: ['expenses', 'month', month],
    queryFn: ({ signal }) => expensesClient.getMonth(month && `${month}-01`, signal),
    placeholderData: keepPreviousData,
  });
}

/** The spending of a year. Without one, it is the last year with payments. */
export function useYear(year?: number) {
  return useQuery({
    queryKey: ['expenses', 'year', year],
    queryFn: ({ signal }) => expensesClient.getYear(year, signal),
    placeholderData: keepPreviousData,
  });
}
