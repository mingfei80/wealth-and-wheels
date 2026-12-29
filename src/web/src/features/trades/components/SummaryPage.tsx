import Alert from '@mui/material/Alert';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { useSummary } from '../api/useSummary';
import { AccountSelect } from './AccountSelect';
import { LinkAlert } from './LinkAlert';
import { PriceRefreshAlert } from './PriceRefreshAlert';
import { SummaryCards } from './SummaryCards';
import { AccountsTable, YearsTable } from './SummaryTables';

/** What the accounts are worth, and where the return came from. */
export function SummaryPage() {
  const [accountId, setAccountId] = useState('');
  const { data: summary, isError } = useSummary(accountId || undefined);

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Summary
      </Typography>
      <Typography color="textSecondary">
        What your accounts are worth, at the last known prices. Total return = worth now + taken out
        − paid in, and % is the total return ÷ everything you paid in.
      </Typography>
      <AccountSelect
        value={accountId}
        onChange={(event) => {
          setAccountId(event.target.value);
        }}
        sx={{ minWidth: 200, alignSelf: 'flex-start' }}
      >
        <MenuItem value="">All accounts</MenuItem>
      </AccountSelect>
      {isError && <Alert severity="error">The summary can’t be loaded. Please try again.</Alert>}
      <PriceRefreshAlert />
      {summary && summary.unpricedCount > 0 && (
        <LinkAlert severity="info" to="/trades/current" linkText="Go to Current">
          Companies without a price: {summary.unpricedCount}. Their shares count at what they cost.
        </LinkAlert>
      )}
      {summary && summary.warningCount > 0 && (
        <LinkAlert severity="warning" to="/trades/company-events" linkText="Go to Company events">
          Holdings that don’t add up: {summary.warningCount}. Their figures may be wrong.
        </LinkAlert>
      )}
      {summary && (
        <>
          <SummaryCards figures={summary.total} />
          <Typography variant="h5" component="h2">
            Accounts
          </Typography>
          <AccountsTable {...summary} />
          <Typography variant="h5" component="h2">
            Years
          </Typography>
          <Typography color="textSecondary">
            Each amount counts in the year it was paid. That is different from History, where
            dividends count in the year you sold the shares, so don’t add the two pages together.
            All sales count here, approved or not. Bonuses include the government bonus.
          </Typography>
          <Typography color="textSecondary">
            The grey columns aren’t part of the total: what you pay in or take out isn’t profit, and
            charges are already inside the profits. “≈” is an estimate of a currency charge that
            some brokers hide in their exchange rate.
          </Typography>
          <YearsTable {...summary} />
        </>
      )}
    </Stack>
  );
}
