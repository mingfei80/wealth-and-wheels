import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import {
  SortDirection,
  type ApproveSalesResponse,
  type SaleKey,
  type SaleStatus,
} from '../../../api/generated/client';

export interface SaleFilters {
  year?: number;
  accountId?: string;
  status?: SaleStatus;
}

interface SalesQuery extends SaleFilters {
  /** Starts at 1. */
  page: number;
  pageSize: number;
}

/** One page of sales, newest first. */
export function useSales(query: SalesQuery) {
  return useQuery({
    queryKey: ['trades', 'sales', query],
    queryFn: ({ signal }) =>
      tradesClient.getSales(
        query.page,
        query.pageSize,
        undefined,
        SortDirection.Desc,
        query.year,
        query.accountId,
        query.status,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}

/** The years with sales, newest first. */
export function useSaleYears() {
  return useQuery({
    queryKey: ['trades', 'sale-years'],
    queryFn: async ({ signal }) =>
      (await tradesClient.getSaleYears(1, 100, undefined, undefined, signal)).items,
  });
}

export type SaleChange =
  | { kind: 'approve' | 'undo'; sale: SaleKey }
  /** All years when there is no year. */
  | { kind: 'approveAll'; year?: number }
  | { kind: 'lock' | 'unlock'; year: number };

/** Approves sales, undoes that, or locks a year. Returns the counts when many sales are approved together. */
export function useChangeSales() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (change: SaleChange): Promise<ApproveSalesResponse | null> => {
      switch (change.kind) {
        case 'approve':
          await tradesClient.approveSale(change.sale);
          return null;
        case 'undo':
          await tradesClient.undoSaleApproval(change.sale);
          return null;
        case 'approveAll':
          return tradesClient.approveSales({ year: change.year });
        case 'lock':
          await tradesClient.lockYear(change.year);
          return null;
        case 'unlock':
          await tradesClient.unlockYear(change.year);
          return null;
      }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades'] }),
  });
}
