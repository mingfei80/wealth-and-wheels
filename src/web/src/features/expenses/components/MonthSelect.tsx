import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import { MONTH_NAMES } from '../../../lib/format';

interface MonthSelectProps {
  /** 1 to 12. */
  month: number;
  isDisabled: (month: number) => boolean;
  onChange: (month: number) => void;
}

/** A list of the 12 months. */
export function MonthSelect({ month, isDisabled, onChange }: MonthSelectProps) {
  return (
    <TextField
      select
      size="small"
      label="Month"
      value={month}
      onChange={(event) => {
        onChange(Number(event.target.value));
      }}
      sx={{ minWidth: 130 }}
    >
      {MONTH_NAMES.map((name, index) => (
        <MenuItem key={name} value={index + 1} disabled={isDisabled(index + 1)}>
          {name}
        </MenuItem>
      ))}
    </TextField>
  );
}
