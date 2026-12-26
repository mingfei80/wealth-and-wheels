import TextField from '@mui/material/TextField';

interface CodeAndNameFieldsProps {
  exampleCode: string;
  /** The current values. Leave out when adding. */
  current?: { code: string; name: string };
}

/** The two fields that brokers and accounts share. */
export function CodeAndNameFields({ exampleCode, current }: CodeAndNameFieldsProps) {
  return (
    <>
      <TextField
        name="code"
        label="Code"
        helperText={`Letters and digits, such as ${exampleCode}`}
        required
        autoFocus
        defaultValue={current?.code}
        slotProps={{ htmlInput: { maxLength: 10 } }}
      />
      <TextField
        name="name"
        label="Name"
        helperText="Private: saved only in your database"
        required
        defaultValue={current?.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
    </>
  );
}
