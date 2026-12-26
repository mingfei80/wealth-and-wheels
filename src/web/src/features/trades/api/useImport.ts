import { useMutation, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { ImportRequest } from '../../../api/generated/client';
import { readFileAsBase64 } from '../../../lib/readFileAsBase64';

interface PreviewInput {
  accountId: string;
  files: File[];
}

/** Reads the files and shows what would be saved. Saves nothing. Also returns the request, to save it. */
export function usePreviewImport() {
  return useMutation({
    mutationFn: async ({ accountId, files }: PreviewInput) => {
      const contents = await Promise.all(
        files.map(async (file) => ({ name: file.name, content: await readFileAsBase64(file) })),
      );
      const request = { accountId, files: contents };
      return { request, result: await tradesClient.previewImport(request) };
    },
  });
}

/** Saves the new rows. Transactions, companies and accounts can all change, so everything is reloaded. */
export function useCreateImport() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: ImportRequest) => tradesClient.createImport(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades'] }),
  });
}
