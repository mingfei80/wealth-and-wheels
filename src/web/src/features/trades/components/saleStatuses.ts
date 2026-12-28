import { SaleStatus } from '../../../api/generated/client';

export const SALE_STATUSES = {
  [SaleStatus.Suggested]: { label: 'To approve', color: 'info' },
  [SaleStatus.Approved]: { label: 'Approved', color: 'success' },
  [SaleStatus.NeedsReview]: { label: 'Review again', color: 'warning' },
} as const;
