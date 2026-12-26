import MenuItem from '@mui/material/MenuItem';
import TextField, { type TextFieldProps } from '@mui/material/TextField';
import { useBrokers } from '../api/useBrokers';

/** A list of the user's accounts, for example "A1 · My first account". */
export function AccountSelect({ children, ...props }: TextFieldProps) {
  const { data: brokers = [] } = useBrokers();

  return (
    <TextField select label="Account" {...props}>
      {children}
      {brokers
        .flatMap((broker) => broker.accounts)
        .map((account) => (
          <MenuItem key={account.id} value={account.id}>
            {account.code} · {account.name}
          </MenuItem>
        ))}
    </TextField>
  );
}
