import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import {
  AccountType,
  type AccountResponse,
  type BrokerResponse,
} from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { ACCOUNT_TYPE_LABELS } from '../accountTypeLabels';
import { useSaveAccount } from '../api/useSaveAccount';
import { CodeAndNameFields } from './CodeAndNameFields';

interface AccountDialogProps {
  broker: BrokerResponse;
  /** The account to change. Leave out to add a new one. */
  account?: AccountResponse;
  onClose: () => void;
}

export function AccountDialog({ broker, account, onClose }: AccountDialogProps) {
  const save = useSaveAccount(broker.id, account?.id);

  return (
    <FormDialog
      title={account ? `Edit ${account.code}` : `Add account to ${broker.code}`}
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = {
          code: getValue('code'),
          name: getValue('name'),
          accountType: AccountType[getValue('accountType') as keyof typeof AccountType],
          note: getValue('note') || undefined,
        };
        save.mutate(request, { onSuccess: onClose });
      }}
    >
      <CodeAndNameFields exampleCode="A1" current={account} />
      <TextField
        select
        name="accountType"
        label="Type"
        defaultValue={account?.accountType ?? AccountType.Isa}
      >
        {Object.values(AccountType).map((type) => (
          <MenuItem key={type} value={type}>
            {ACCOUNT_TYPE_LABELS[type]}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        name="note"
        label="Note"
        helperText="Optional. Don’t enter the full account number."
        multiline
        defaultValue={account?.note}
        slotProps={{ htmlInput: { maxLength: 500 } }}
      />
    </FormDialog>
  );
}
