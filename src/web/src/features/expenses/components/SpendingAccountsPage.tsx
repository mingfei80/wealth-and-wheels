import EditIcon from '@mui/icons-material/Edit';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import type { SpendingAccountResponse } from '../../../api/generated/client';
import { LoadingScreen } from '../../../components/LoadingScreen';
import { formatDate, joinTexts } from '../../../lib/format';
import { ACCOUNT_TYPE_LABELS } from '../accountLabels';
import { useSpendingAccounts } from '../api/useSpendingAccounts';
import { SpendingAccountDialog } from './SpendingAccountDialog';

/** The cards, bank accounts and wallets that money is spent from, and cash. */
export function SpendingAccountsPage() {
  const { data: accounts, isPending } = useSpendingAccounts();
  const [dialog, setDialog] = useState<{ account?: SpendingAccountResponse } | null>(null);

  if (isPending) {
    return <LoadingScreen />;
  }

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Expenses accounts
        </Typography>
        <Button
          variant="contained"
          onClick={() => {
            setDialog({});
          }}
        >
          Add account
        </Button>
      </Stack>

      {!accounts && <Alert severity="error">The accounts can’t be loaded. Please try again.</Alert>}
      {accounts?.length === 0 && (
        <Typography color="text.secondary">
          Add each card, bank account and online wallet that you spend from.
        </Typography>
      )}
      {accounts && accounts.length > 0 && (
        <Card variant="outlined">
          <List disablePadding>
            {accounts.map((account) => (
              <ListItem
                key={account.id}
                divider
                secondaryAction={
                  <IconButton
                    edge="end"
                    aria-label={`Edit ${account.name}`}
                    onClick={() => {
                      setDialog({ account });
                    }}
                  >
                    <EditIcon />
                  </IconButton>
                }
              >
                <ListItemText
                  primary={account.name}
                  secondary={joinTexts(
                    ACCOUNT_TYPE_LABELS[account.accountType],
                    account.fileFormat ?? '',
                    !!account.importedToDate &&
                      `Imported up to ${formatDate(account.importedToDate)}`,
                    account.note ?? '',
                  )}
                />
              </ListItem>
            ))}
          </List>
        </Card>
      )}

      {dialog && (
        <SpendingAccountDialog
          account={dialog.account}
          onClose={() => {
            setDialog(null);
          }}
        />
      )}
    </Stack>
  );
}
