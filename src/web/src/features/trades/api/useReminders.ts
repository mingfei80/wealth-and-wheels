import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
  type QueryClient,
} from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { SaveReminderRequest } from '../../../api/generated/client';

interface RemindersQuery {
  /** True for the archive. */
  isDone: boolean;
  /** Also what one share costs now, and what it cost on average. */
  shouldIncludePrices?: boolean;
  /** Starts at 1. */
  page: number;
  pageSize: number;
}

/** What is still to do, the earliest date first, or the archive, the latest date first. */
export function useReminders({ isDone, shouldIncludePrices, page, pageSize }: RemindersQuery) {
  return useQuery({
    queryKey: ['trades', 'reminders', isDone, shouldIncludePrices, page, pageSize],
    queryFn: ({ signal }) =>
      tradesClient.getReminders(
        page,
        pageSize,
        undefined,
        undefined,
        isDone,
        shouldIncludePrices,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}

/** How many are overdue or due in the next 7 days. 0 until it is known. */
export function useDueReminderCount(): number {
  return useReminders({ isDone: false, page: 1, pageSize: 1 }).data?.dueCount ?? 0;
}

/** Adds a reminder, or changes the one with this ID. */
export function useSaveReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: SaveReminderRequest) => tradesClient.saveReminder(request),
    onSuccess: () => refreshReminders(queryClient),
  });
}

export function useDeleteReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => tradesClient.deleteReminder(id),
    onSuccess: () => refreshReminders(queryClient),
  });
}

/** Current shows them too. */
function refreshReminders(queryClient: QueryClient) {
  void queryClient.invalidateQueries({ queryKey: ['trades', 'current'] });
  return queryClient.invalidateQueries({ queryKey: ['trades', 'reminders'] });
}
