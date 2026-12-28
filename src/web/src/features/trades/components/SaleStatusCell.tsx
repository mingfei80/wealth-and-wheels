import Chip from '@mui/material/Chip';
import { SaleStatus, type SaleResponse } from '../../../api/generated/client';
import { formatMoney } from '../../../lib/format';
import { SALE_STATUSES } from './saleStatuses';

/** The status of a sale, and what the user approved before when that has changed. */
export function SaleStatusCell({ sale }: { sale: SaleResponse }) {
  return (
    <>
      <Chip size="small" {...SALE_STATUSES[sale.status]} />
      {sale.status === SaleStatus.NeedsReview &&
        sale.approvedProfitGbp != null &&
        ` was ${formatMoney(sale.approvedProfitGbp, 'GBP')}`}
      {sale.hasWarning && sale.status === SaleStatus.Suggested && ' doesn’t add up'}
    </>
  );
}
