import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import type { ReminderResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useSaveReminder } from '../api/useReminders';

interface ReminderDoneDialogProps {
  reminder: ReminderResponse;
  onClose: () => void;
}

/** Moves a reminder to the archive, and asks what the user did about it. */
export function ReminderDoneDialog({ reminder, onClose }: ReminderDoneDialogProps) {
  const save = useSaveReminder();

  return (
    <FormDialog
      title="Move to Archive"
      submitLabel="Done"
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = { ...reminder, comment: getValue('comment'), isDone: true };
        save.mutate(request, { onSuccess: onClose });
      }}
    >
      <Typography>{reminder.text}</Typography>
      <TextField
        name="comment"
        defaultValue={reminder.comment}
        label="What did you do? (optional)"
        multiline
        autoFocus
        slotProps={{ htmlInput: { maxLength: 500 } }}
      />
    </FormDialog>
  );
}
