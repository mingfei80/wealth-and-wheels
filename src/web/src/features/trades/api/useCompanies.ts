import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tradesClient } from '../../../api/apiClient';
import type { SortDirection } from '../../../api/generated/client';
import { SECURITIES_KEY } from './useSecurities';

interface CompaniesQuery {
  /** Starts at 1. */
  page: number;
  pageSize: number;
  sortDirection?: SortDirection;
  search: string;
}

/** One page of companies, sorted by name. */
export function useCompanies(query: CompaniesQuery) {
  return useQuery({
    queryKey: [...SECURITIES_KEY, 'page', query],
    queryFn: ({ signal }) =>
      tradesClient.getSecurities(
        query.page,
        query.pageSize,
        undefined,
        query.sortDirection,
        query.search,
        signal,
      ),
    placeholderData: keepPreviousData,
  });
}

export type CompanyChange =
  | { kind: 'addName'; companyId: string; name: string }
  | { kind: 'moveName'; nameId: string; toCompanyId: string }
  | { kind: 'deleteName'; nameId: string }
  | { kind: 'join'; companyId: string; intoCompanyId: string };

/** Changes a company's names, or joins two companies. Transactions show the name, so they are reloaded too. */
export function useChangeCompany() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (change: CompanyChange) => {
      switch (change.kind) {
        case 'addName':
          return tradesClient.addSecurityName(change.companyId, { name: change.name });
        case 'moveName':
          return tradesClient.moveSecurityName(change.nameId, { securityId: change.toCompanyId });
        case 'deleteName':
          return tradesClient.deleteSecurityName(change.nameId);
        case 'join':
          return tradesClient.joinSecurity(change.companyId, {
            intoSecurityId: change.intoCompanyId,
          });
      }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['trades'] }),
  });
}
