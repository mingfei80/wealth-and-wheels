import EditIcon from '@mui/icons-material/Edit';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardActions from '@mui/material/CardActions';
import CardHeader from '@mui/material/CardHeader';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import type { AccountResponse, BrokerResponse } from '../../../api/generated/client';
import { formatDate } from '../../../lib/format';
import { ACCOUNT_TYPE_LABELS } from '../accountTypeLabels';

interface BrokerCardProps {
  broker: BrokerResponse;
  onEditBroker: () => void;
  onAddAccount: () => void;
  onEditAccount: (account: AccountResponse) => void;
}

/** One broker and the accounts held there. */
export function BrokerCard({ broker, onEditBroker, onAddAccount, onEditAccount }: BrokerCardProps) {
  return (
    <Card variant="outlined">
      <CardHeader
        title={`${broker.code} · ${broker.name}`}
        slotProps={{ title: { variant: 'h6', component: 'h2' } }}
        action={
          <IconButton aria-label={`Edit ${broker.code}`} onClick={onEditBroker}>
            <EditIcon />
          </IconButton>
        }
      />
      <List disablePadding>
        {broker.accounts.map((account) => (
          <ListItem
            key={account.id}
            divider
            secondaryAction={
              <IconButton
                edge="end"
                aria-label={`Edit ${account.code}`}
                onClick={() => {
                  onEditAccount(account);
                }}
              >
                <EditIcon />
              </IconButton>
            }
          >
            <ListItemText
              primary={`${account.code} · ${account.name}`}
              secondary={[
                ACCOUNT_TYPE_LABELS[account.accountType],
                account.importedToDate && `Imported up to ${formatDate(account.importedToDate)}`,
                account.note,
              ]
                .filter(Boolean)
                .join(' · ')}
            />
          </ListItem>
        ))}
      </List>
      <CardActions>
        <Button onClick={onAddAccount}>Add account</Button>
      </CardActions>
    </Card>
  );
}
