import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import {
  SpendingAccountType,
  StatementFormat,
  type SpendingAccountResponse,
} from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { ACCOUNT_TYPE_LABELS, FILE_FORMAT_LABELS } from '../accountLabels';
import { useSaveSpendingAccount } from '../api/useSaveSpendingAccount';

interface SpendingAccountDialogProps {
  /** The account to change. Leave out to add a new one. */
  account?: SpendingAccountResponse;
  onClose: () => void;
}

export function SpendingAccountDialog({ account, onClose }: SpendingAccountDialogProps) {
  const save = useSaveSpendingAccount(account?.id);
  const [accountType, setAccountType] = useState(
    account?.accountType ?? SpendingAccountType.CreditCard,
  );

  return (
    <FormDialog
      title={account ? `Edit ${account.name}` : 'Add account'}
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = {
          name: getValue('name'),
          accountType,
          // Cash has no such field, so this is undefined for cash.
          fileFormat: StatementFormat[getValue('fileFormat') as keyof typeof StatementFormat],
          note: getValue('note') || undefined,
        };
        save.mutate(request, { onSuccess: onClose });
      }}
    >
      <TextField
        name="name"
        label="Name"
        helperText="Private: saved only in your database"
        required
        autoFocus
        defaultValue={account?.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
      <TextField
        select
        label="Type"
        value={accountType}
        onChange={(event) => {
          setAccountType(
            SpendingAccountType[event.target.value as keyof typeof SpendingAccountType],
          );
        }}
      >
        {Object.values(SpendingAccountType).map((type) => (
          <MenuItem key={type} value={type}>
            {ACCOUNT_TYPE_LABELS[type]}
          </MenuItem>
        ))}
      </TextField>
      {accountType !== SpendingAccountType.Cash && (
        <TextField
          select
          name="fileFormat"
          label="Statement files"
          required
          defaultValue={account?.fileFormat ?? ''}
        >
          {Object.entries(FILE_FORMAT_LABELS).map(([format, label]) => (
            <MenuItem key={format} value={format}>
              {label}
            </MenuItem>
          ))}
        </TextField>
      )}
      <TextField
        name="note"
        label="Note"
        helperText="Optional. Don’t enter the full account or card number."
        multiline
        defaultValue={account?.note}
        slotProps={{ htmlInput: { maxLength: 500 } }}
      />
    </FormDialog>
  );
}
