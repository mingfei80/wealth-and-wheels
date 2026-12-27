import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import { SortDirection, type CreateCompanyEventRequest } from '../../../api/generated/client';

interface Paging {
  /** Starts at 1. */
  page: number;
  pageSize: number;
}

/** Shares held in each account. Holdings with a warning come first. */
export function useHoldings({ page, pageSize }: Paging) {
  return useQuery({
    queryKey: ['trades', 'holdings', page, pageSize],
    queryFn: ({ signal }) => tradesClient.getHoldings(page, pageSize, undefined, undefined, signal),
    placeholderData: keepPreviousData,
  });
}

/** Saved events, newest first. */
export function useCompanyEvents({ page, pageSize }: Paging) {
  return useQuery({
    queryKey: ['trades', 'company-events', page, pageSize],
    queryFn: ({ signal }) =>
      tradesClient.getCompanyEvents(page, pageSize, undefined, SortDirection.Desc, signal),
    placeholderData: keepPreviousData,
  });
}

/** Shows what an event would change. Saves nothing. Also returns the request, to save exactly that. */
export function usePreviewCompanyEvent() {
  return useMutation({
    mutationFn: async (request: CreateCompanyEventRequest) => ({
      request,
      changes: await tradesClient.previewCompanyEvent(request),
    }),
  });
}

export function useCreateCompanyEvent() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateCompanyEventRequest) => tradesClient.createCompanyEvent(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades'] }),
  });
}

export function useDeleteCompanyEvent() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => tradesClient.deleteCompanyEvent(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades'] }),
  });
}
