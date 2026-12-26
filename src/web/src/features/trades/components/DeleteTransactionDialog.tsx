import Typography from '@mui/material/Typography';
import type { TransactionResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatDate, formatMoney } from '../../../lib/format';
import { useDeleteTransaction } from '../api/useDeleteTransaction';

interface DeleteTransactionDialogProps {
  transaction: TransactionResponse;
  onClose: () => void;
}

export function DeleteTransactionDialog({ transaction, onClose }: DeleteTransactionDialogProps) {
  const remove = useDeleteTransaction();

  return (
    <FormDialog
      title="Delete this transaction?"
      submitLabel="Delete"
      error={remove.error}
      isSaving={remove.isPending}
      onClose={onClose}
      onSubmit={() => {
        remove.mutate(transaction.id, { onSuccess: onClose });
      }}
    >
      <Typography>
        {[
          formatDate(transaction.tradeDate),
          transaction.type,
          transaction.securityName,
          formatMoney(transaction.amountGbp, 'GBP'),
        ]
          .filter(Boolean)
          .join(' · ')}
      </Typography>
      <Typography color="text.secondary">This can’t be undone.</Typography>
    </FormDialog>
  );
}
