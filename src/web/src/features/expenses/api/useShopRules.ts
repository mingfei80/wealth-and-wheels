import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type { SaveShopRuleRequest, SortDirection } from '../../../api/generated/client';

interface ShopRulesQuery {
  /** Starts at 1. */
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDirection?: SortDirection;
  /** A part of the text, the shop name or the category name. */
  search?: string;
}

/** One page of shop rules. Shows the previous page while the next one loads. */
export function useShopRules({ page, pageSize, sortBy, sortDirection, search }: ShopRulesQuery) {
  return useQuery({
    queryKey: ['expenses', 'shop-rules', page, pageSize, sortBy, sortDirection, search],
    queryFn: ({ signal }) =>
      expensesClient.getShopRules(page, pageSize, sortBy, sortDirection, search, signal),
    placeholderData: keepPreviousData,
  });
}

/** Every change sorts all payments again, so everything about expenses is loaded again. */
function useShopRuleChange<TInput, TResult>(mutationFn: (input: TInput) => Promise<TResult>) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['expenses'] }),
  });
}

/** Without an id, it adds a rule. */
export function useSaveShopRule() {
  return useShopRuleChange((request: SaveShopRuleRequest) => expensesClient.saveShopRule(request));
}

export function useDeleteShopRule() {
  return useShopRuleChange((id: string) => expensesClient.deleteShopRule(id));
}
