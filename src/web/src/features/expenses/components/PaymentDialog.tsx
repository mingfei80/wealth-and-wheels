import Checkbox from '@mui/material/Checkbox';
import FormControlLabel from '@mui/material/FormControlLabel';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import type { PaymentResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatDate, formatMoney, joinTexts } from '../../../lib/format';
import { useUpdatePayment } from '../api/usePayments';
import { readSorting } from '../readSorting';
import { SortingFields } from './SortingFields';

interface PaymentDialogProps {
  payment: PaymentResponse;
  onClose: () => void;
}

/** Changes how one payment is sorted, and its note. Shop rules then leave it alone. */
export function PaymentDialog({ payment, onClose }: PaymentDialogProps) {
  const update = useUpdatePayment();
  const [isSetByHand, setIsSetByHand] = useState(true);

  return (
    <FormDialog
      title="Change payment"
      error={update.error}
      isSaving={update.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const sorting = isSetByHand && readSorting(getValue);
        const request = { isSetByHand, ...sorting, note: getValue('note') || undefined };
        update.mutate({ id: payment.id, request }, { onSuccess: onClose });
      }}
    >
      <Typography color="text.secondary">
        {joinTexts(
          formatDate(payment.paymentDate),
          formatMoney(payment.amountGbp),
          payment.description,
          payment.accountName,
        )}
      </Typography>
      <FormControlLabel
        control={
          <Checkbox
            checked={isSetByHand}
            onChange={(event) => {
              setIsSetByHand(event.target.checked);
            }}
          />
        }
        label="Set by hand"
      />
      {isSetByHand ? (
        <SortingFields values={payment} />
      ) : (
        <Typography>The shop rules choose the shop, type and category.</Typography>
      )}
      <TextField
        name="note"
        label="Note"
        multiline
        defaultValue={payment.note}
        slotProps={{ htmlInput: { maxLength: 500 } }}
      />
    </FormDialog>
  );
}
