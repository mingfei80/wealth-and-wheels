import TextField, { type TextFieldProps } from '@mui/material/TextField';

/** A number of zero or more, with any number of decimals. */
export function NumberField(props: TextFieldProps) {
  return (
    <TextField
      type="number"
      fullWidth
      slotProps={{ htmlInput: { min: 0, step: 'any' } }}
      {...props}
    />
  );
}
