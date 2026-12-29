import Alert, { type AlertProps } from '@mui/material/Alert';
import Button from '@mui/material/Button';
import type { ReactNode } from 'react';
import { Link } from 'react-router';

interface LinkAlertProps {
  severity: AlertProps['severity'];
  to: string;
  linkText: string;
  children: ReactNode;
}

/** A message with a button to the page where the user can do something about it. */
export function LinkAlert({ severity, to, linkText, children }: LinkAlertProps) {
  return (
    <Alert
      severity={severity}
      action={
        <Button component={Link} to={to} color="inherit" size="small">
          {linkText}
        </Button>
      }
    >
      {children}
    </Alert>
  );
}
