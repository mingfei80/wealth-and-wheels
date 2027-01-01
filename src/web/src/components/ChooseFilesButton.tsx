import Button from '@mui/material/Button';

interface ChooseFilesButtonProps {
  isDisabled: boolean;
  isLoading: boolean;
  onChoose: (files: File[]) => void;
}

/** Opens the browser's file window for one or more CSV files. */
export function ChooseFilesButton({ isDisabled, isLoading, onChoose }: ChooseFilesButtonProps) {
  return (
    <Button component="label" variant="outlined" disabled={isDisabled} loading={isLoading}>
      Choose files
      <input
        hidden
        type="file"
        accept=".csv"
        multiple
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
