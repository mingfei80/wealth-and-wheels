import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { SaveReminderRequest } from '../../../api/generated/client';

interface RemindersQuery {
  /** True for the archive. */
  isDone: boolean;
  /** Starts at 1. */
  page: number;
  pageSize: number;
}

/** What is still to do, the earliest date first, or the archive, the latest date first. */
export function useReminders({ isDone, page, pageSize }: RemindersQuery) {
  return useQuery({
    queryKey: ['trades', 'reminders', isDone, page, pageSize],
    queryFn: ({ signal }) =>
      tradesClient.getReminders(page, pageSize, undefined, undefined, isDone, signal),
    placeholderData: keepPreviousData,
  });
}

/** Adds a reminder, or changes the one with this ID. */
export function useSaveReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: SaveReminderRequest) => tradesClient.saveReminder(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades', 'reminders'] }),
  });
}
