import Button from '@mui/material/Button';

interface ChooseFilesButtonProps {
  label?: string;
  isMultiple?: boolean;
  isDisabled: boolean;
  isLoading: boolean;
  onChoose: (files: File[]) => void;
}

/** Opens the browser's file window for one or more CSV files. */
export function ChooseFilesButton({
  label = 'Choose files',
  isMultiple = true,
  isDisabled,
  isLoading,
  onChoose,
}: ChooseFilesButtonProps) {
  return (
    <Button component="label" variant="outlined" disabled={isDisabled} loading={isLoading}>
      {label}
      <input
        hidden
        type="file"
        accept=".csv"
        multiple={isMultiple}
        onChange={(event) => {
          const files = [...(event.target.files ?? [])];
          // Lets the same file be chosen again.
          event.target.value = '';
          if (files.length > 0) {
            onChoose(files);
          }
        }}
      />
    </Button>
  );
}
