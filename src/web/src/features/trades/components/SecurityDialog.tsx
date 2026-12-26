import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import type { SecurityResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useCreateSecurity } from '../api/useCreateSecurity';

const CURRENCIES = ['GBP', 'USD', 'EUR'];

interface SecurityDialogProps {
  onAdded: (security: SecurityResponse) => void;
  onClose: () => void;
}

export function SecurityDialog({ onAdded, onClose }: SecurityDialogProps) {
  const create = useCreateSecurity();

  return (
    <FormDialog
      title="Add company or fund"
      error={create.error}
      isSaving={create.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = {
          name: getValue('name'),
          quoteCurrency: getValue('quoteCurrency'),
          ticker: getValue('ticker') || undefined,
          isin: getValue('isin') || undefined,
        };
        create.mutate(request, { onSuccess: onAdded });
      }}
    >
      <TextField
        name="name"
        label="Name"
        required
        autoFocus
        slotProps={{ htmlInput: { maxLength: 200 } }}
      />
      <TextField
        select
        name="quoteCurrency"
        label="Currency"
        helperText="The currency its price is quoted in"
        defaultValue="GBP"
      >
        {CURRENCIES.map((currency) => (
          <MenuItem key={currency} value={currency}>
            {currency}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        name="ticker"
        label="Ticker"
        helperText="Optional"
        slotProps={{ htmlInput: { maxLength: 20 } }}
      />
      <TextField
        name="isin"
        label="ISIN"
        helperText="Optional, 12 letters and digits"
        slotProps={{ htmlInput: { maxLength: 12 } }}
      />
    </FormDialog>
  );
}
