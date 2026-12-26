import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import type { AccountResponse, BrokerResponse } from '../../../api/generated/client';
import { LoadingScreen } from '../../../components/LoadingScreen';
import { useBrokers } from '../api/useBrokers';
import { AccountDialog } from './AccountDialog';
import { BrokerCard } from './BrokerCard';
import { BrokerDialog } from './BrokerDialog';

type OpenDialog =
  | { kind: 'broker'; broker?: BrokerResponse }
  | { kind: 'account'; broker: BrokerResponse; account?: AccountResponse };

/** Brokers and their accounts: add them, and change their codes and private names. */
export function AccountsPage() {
  const { data: brokers, isPending } = useBrokers();
  const [dialog, setDialog] = useState<OpenDialog | null>(null);

  const closeDialog = () => {
    setDialog(null);
  };

  if (isPending) {
    return <LoadingScreen />;
  }

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Accounts
        </Typography>
        <Button
          variant="contained"
          onClick={() => {
            setDialog({ kind: 'broker' });
          }}
        >
          Add broker
        </Button>
      </Stack>

      {!brokers && <Alert severity="error">The accounts can’t be loaded. Please try again.</Alert>}
      {brokers?.length === 0 && (
        <Typography color="text.secondary">Add a broker first, then its accounts.</Typography>
      )}
      {brokers?.map((broker) => (
        <BrokerCard
          key={broker.id}
          broker={broker}
          onEditBroker={() => {
            setDialog({ kind: 'broker', broker });
          }}
          onAddAccount={() => {
            setDialog({ kind: 'account', broker });
          }}
          onEditAccount={(account) => {
            setDialog({ kind: 'account', broker, account });
          }}
        />
      ))}

      {dialog?.kind === 'broker' && <BrokerDialog broker={dialog.broker} onClose={closeDialog} />}
      {dialog?.kind === 'account' && (
        <AccountDialog broker={dialog.broker} account={dialog.account} onClose={closeDialog} />
      )}
    </Stack>
  );
}
