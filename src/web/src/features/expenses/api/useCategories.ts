import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type {
  CategoryGroupOrder,
  CategoryGroupRequest,
  CategoryRequest,
} from '../../../api/generated/client';
import { joinTexts } from '../../../lib/format';

const CATEGORIES_KEY = ['expenses', 'categories'];

// The API's largest page. Nobody has 100 groups, so the screens need no paging.
const PAGE_SIZE = 100;

/** Without an id, it adds a new one. */
export type CategoryChange =
  | { kind: 'addDefaults' }
  | { kind: 'saveCategory'; id?: string; request: CategoryRequest }
  | { kind: 'saveGroup'; id?: string; request: CategoryGroupRequest }
  | { kind: 'saveOrder'; groups: CategoryGroupOrder[] }
  | { kind: 'join'; id: string; intoCategoryId: string }
  | { kind: 'deleteGroup'; id: string };

/** The groups with their categories, in the user's own order. */
export function useCategories() {
  return useQuery({
    queryKey: CATEGORIES_KEY,
    queryFn: async ({ signal }) =>
      (await expensesClient.getCategories(1, PAGE_SIZE, undefined, undefined, signal)).items,
  });
}

/** Every category to choose from, as "Food · Groceries". Undefined while they load. */
export function useCategoryOptions() {
  const { data: groups } = useCategories();
  return groups?.flatMap((group) =>
    group.categories.map(({ id, name }) => ({ id, label: joinTexts(group.name, name) })),
  );
}

/** Every change to the groups and categories. It is done when the list is loaded again. */
export function useChangeCategories() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (change: CategoryChange) => {
      switch (change.kind) {
        case 'addDefaults':
          return expensesClient.createDefaultCategories();
        case 'saveCategory':
          return change.id
            ? expensesClient.updateCategory(change.id, change.request)
            : expensesClient.createCategory(change.request);
        case 'saveGroup':
          return change.id
            ? expensesClient.updateCategoryGroup(change.id, change.request)
            : expensesClient.createCategoryGroup(change.request);
        case 'saveOrder':
          return expensesClient.saveCategoryOrder({ groups: change.groups });
        case 'join':
          return expensesClient.joinCategory(change.id, { intoCategoryId: change.intoCategoryId });
        case 'deleteGroup':
          return expensesClient.deleteCategoryGroup(change.id);
      }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CATEGORIES_KEY }),
  });
}
