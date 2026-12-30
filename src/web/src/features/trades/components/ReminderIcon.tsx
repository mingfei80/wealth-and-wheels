import EventNoteIcon from '@mui/icons-material/EventNote';
import IconButton from '@mui/material/IconButton';
import Tooltip from '@mui/material/Tooltip';
import { Link } from 'react-router';
import type { CurrentHoldingResponse } from '../../../api/generated/client';
import { formatDate, joinTexts } from '../../../lib/format';
import { REMINDER_PLANS } from './reminderPlans';

/** Shows that a company has something to do. Pointing at it shows what, and a click opens the reminders. */
export function ReminderIcon({ securityName, reminders }: CurrentHoldingResponse) {
  return (
    reminders.length > 0 && (
      <Tooltip
        title={reminders.map(({ text, dueDate, plan }, index) => (
          <div key={index}>
            {joinTexts(!!dueDate && formatDate(dueDate), !!plan && REMINDER_PLANS[plan], text)}
          </div>
        ))}
      >
        <IconButton
          component={Link}
          to="/trades/reminders"
          size="small"
          color="primary"
          aria-label={`Reminders about ${securityName}`}
        >
          <EventNoteIcon fontSize="small" />
        </IconButton>
      </Tooltip>
    )
  );
}
