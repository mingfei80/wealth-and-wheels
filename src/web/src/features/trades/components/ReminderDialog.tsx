import Checkbox from '@mui/material/Checkbox';
import FormControlLabel from '@mui/material/FormControlLabel';
import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import { ReminderPlan, ReminderStatus, type ReminderResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useSaveReminder } from '../api/useReminders';
import { REMINDER_PLANS } from './reminderPlans';
import { SecurityPicker, type SecurityOption } from './SecurityPicker';

const TEXT_LIMIT = { htmlInput: { maxLength: 500 } };

interface ReminderDialogProps {
  /** The reminder to change. Leave out to add a new one. */
  reminder?: ReminderResponse;
  onClose: () => void;
}

/** Adds or changes a reminder. Only the note is required. */
export function ReminderDialog({ reminder, onClose }: ReminderDialogProps) {
  const save = useSaveReminder();
  const [dueDate, setDueDate] = useState(reminder?.dueDate ?? '');
  const [security, setSecurity] = useState<SecurityOption | null>(
    reminder?.securityId ? { id: reminder.securityId, name: reminder.securityName ?? '' } : null,
  );

  return (
    <FormDialog
      title={reminder ? 'Edit reminder' : 'Add reminder'}
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = {
          id: reminder?.id,
          text: getValue('text'),
          securityId: security?.id,
          dueDate: dueDate || undefined,
          isDateGuess: getValue('isDateGuess') !== '',
          plan: ReminderPlan[getValue('plan') as keyof typeof ReminderPlan],
          comment: getValue('comment'),
          isDone: reminder?.status === ReminderStatus.Done,
        };
        save.mutate(request, { onSuccess: onClose });
      }}
    >
      <TextField
        name="text"
        defaultValue={reminder?.text}
        label="Note"
        required
        multiline
        autoFocus
        slotProps={TEXT_LIMIT}
      />
      <SecurityPicker value={security} onChange={setSecurity} label="Company (optional)" />
      <TextField
        value={dueDate}
        onChange={(event) => {
          setDueDate(event.target.value);
        }}
        type="date"
        label="Date (optional)"
        slotProps={{ inputLabel: { shrink: true } }}
      />
      <FormControlLabel
        control={<Checkbox name="isDateGuess" defaultChecked={reminder?.isDateGuess} />}
        // Without a date there is nothing to guess, and a disabled box isn't sent.
        disabled={!dueDate}
        label="The date is a guess"
      />
      <TextField select name="plan" label="Plan" defaultValue={reminder?.plan ?? ''}>
        <MenuItem value="">No plan</MenuItem>
        {Object.values(ReminderPlan).map((plan) => (
          <MenuItem key={plan} value={plan}>
            {REMINDER_PLANS[plan]}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        name="comment"
        defaultValue={reminder?.comment}
        label="What I did (optional)"
        multiline
        slotProps={TEXT_LIMIT}
      />
    </FormDialog>
  );
}
