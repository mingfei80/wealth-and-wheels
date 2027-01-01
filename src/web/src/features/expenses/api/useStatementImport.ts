import { useMutation, useQueryClient } from '@tanstack/react-query';
import { expensesClient } from '../../../api/apiClient';
import type { StatementImportRequest } from '../../../api/generated/client';
import { toIsoDate } from '../../../lib/dates';
import { readFileAsBase64 } from '../../../lib/readFileAsBase64';

interface PreviewInput {
  spendingAccountId: string;
  files: File[];
}

/** Reads the files and shows what would be saved. Saves nothing. Also returns the request, to save it. */
export function usePreviewStatementImport() {
  return useMutation({
    mutationFn: async ({ spendingAccountId, files }: PreviewInput) => {
      const contents = await Promise.all(
        files.map(async (file) => ({
          name: file.name,
          content: await readFileAsBase64(file),
          // For a download, the day it was made. The API needs it to know how far the file is complete.
          modifiedDate: toIsoDate(new Date(file.lastModified)),
        })),
      );
      const request = { spendingAccountId, files: contents };
      return { request, result: await expensesClient.previewStatementImport(request) };
    },
  });
}

/** Saves the new payments, and how far the account is complete. */
export function useCreateStatementImport() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: StatementImportRequest) => expensesClient.createStatementImport(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['expenses'] }),
  });
}
