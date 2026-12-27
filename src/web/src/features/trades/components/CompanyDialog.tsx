import DeleteIcon from '@mui/icons-material/Delete';
import DriveFileMoveIcon from '@mui/icons-material/DriveFileMove';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import type { SecurityNameResponse, SecurityResponse } from '../../../api/generated/client';
import { useChangeCompany } from '../api/useCompanies';
import { PickCompanyDialog } from './PickCompanyDialog';

interface CompanyDialogProps {
  company: SecurityResponse;
  onClose: () => void;
}

/** A company's other names, and joining it with another company. */
export function CompanyDialog({ company, onClose }: CompanyDialogProps) {
  const [newName, setNewName] = useState('');
  const [movingName, setMovingName] = useState<SecurityNameResponse | null>(null);
  const [isJoining, setIsJoining] = useState(false);
  const change = useChangeCompany();

  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>{company.name}</DialogTitle>
      <DialogContent>
        <Stack spacing={2}>
          {change.error && <Alert severity="error">{getErrorMessage(change.error)}</Alert>}
          <Typography color="text.secondary">
            Imports use these names to find the company. When you remove a broker’s name, the next
            import that has it asks again. Saved transactions stay as they are.
          </Typography>
          <List dense disablePadding>
            {company.otherNames.map((name) => (
              <ListItem
                key={name.id}
                divider
                secondaryAction={
                  <>
                    <IconButton
                      aria-label={`Move ${name.name}`}
                      title="Move to another company"
                      onClick={() => {
                        setMovingName(name);
                      }}
                    >
                      <DriveFileMoveIcon fontSize="small" />
                    </IconButton>
                    <IconButton
                      edge="end"
                      aria-label={`Remove ${name.name}`}
                      title="Remove"
                      disabled={change.isPending}
                      onClick={() => {
                        change.mutate({ kind: 'deleteName', nameId: name.id });
                      }}
                    >
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </>
                }
              >
                <ListItemText
                  sx={{ pr: 6 }}
                  primary={name.name}
                  secondary={name.brokerCode ? `Used by ${name.brokerCode}` : 'Added by you'}
                />
              </ListItem>
            ))}
          </List>
          <Stack
            component="form"
            direction="row"
            spacing={2}
            onSubmit={(event) => {
              event.preventDefault();
              change.mutate(
                { kind: 'addName', companyId: company.id, name: newName },
                {
                  onSuccess: () => {
                    setNewName('');
                  },
                },
              );
            }}
          >
            <TextField
              label="Other or old name"
              fullWidth
              size="small"
              value={newName}
              onChange={(event) => {
                setNewName(event.target.value);
              }}
              slotProps={{ htmlInput: { maxLength: 200 } }}
            />
            <Button type="submit" disabled={!newName.trim()} loading={change.isPending}>
              Add
            </Button>
          </Stack>
        </Stack>
      </DialogContent>
      <DialogActions sx={{ justifyContent: 'space-between' }}>
        <Button
          color="warning"
          onClick={() => {
            setIsJoining(true);
          }}
        >
          Join with another company
        </Button>
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
      {movingName && (
        <PickCompanyDialog
          title={`Move “${movingName.name}”`}
          description="Later imports use this name for the company you pick. Saved transactions stay with this one."
          submitLabel="Move"
          companyId={company.id}
          getChange={(toCompanyId) => ({ kind: 'moveName', nameId: movingName.id, toCompanyId })}
          onSaved={() => {
            setMovingName(null);
          }}
          onClose={() => {
            setMovingName(null);
          }}
        />
      )}
      {isJoining && (
        <PickCompanyDialog
          title={`Join “${company.name}” with`}
          description={`Pick the company to keep. It gets the names and transactions (${String(company.transactionCount)}) of “${company.name}”, which is then removed. Only join the same share class. This can’t be undone.`}
          submitLabel="Join"
          companyId={company.id}
          getChange={(intoCompanyId) => ({ kind: 'join', companyId: company.id, intoCompanyId })}
          onSaved={onClose}
          onClose={() => {
            setIsJoining(false);
          }}
        />
      )}
    </Dialog>
  );
}
