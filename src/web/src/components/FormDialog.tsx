import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog, { type DialogProps } from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import type { ReactNode } from 'react';
import { getErrorMessage } from '../api/getErrorMessage';

interface FormDialogProps {
  title: string;
  children: ReactNode;
  error: Error | null;
  isSaving: boolean;
  /** The text on the main button. */
  submitLabel?: string;
  maxWidth?: DialogProps['maxWidth'];
  /** Called with a function that reads a field by its name. */
  onSubmit: (getValue: (field: string) => string) => void;
  onClose: () => void;
}

/** A dialog with a form, Cancel and a main button. Render it only while it is open, so each use starts fresh. */
export function FormDialog({
  title,
  children,
  error,
  isSaving,
  submitLabel = 'Save',
  maxWidth = 'xs',
  onSubmit,
  onClose,
}: FormDialogProps) {
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth={maxWidth}>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          onSubmit((field) => {
            const value = data.get(field);
            return typeof value === 'string' ? value : '';
          });
        }}
      >
        <DialogTitle>{title}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
            {children}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="contained" loading={isSaving}>
            {submitLabel}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
