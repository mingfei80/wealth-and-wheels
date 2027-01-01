import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type {
  SaveShopRuleRequest,
  ShopRuleFileRequest,
  SortDirection,
} from '../../../api/generated/client';
import { readFileAsBase64 } from '../../../lib/readFileAsBase64';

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

/** Shows what loading the file would do. Saves nothing. Also returns the request, to load it. */
export function usePreviewShopRules() {
  return useMutation({
    mutationFn: async (file: File) => {
      const request = { file: { name: file.name, content: await readFileAsBase64(file) } };
      return { request, rows: await expensesClient.previewShopRules(request) };
    },
  });
}

export function useLoadShopRules() {
  return useShopRuleChange((request: ShopRuleFileRequest) => expensesClient.loadShopRules(request));
}
