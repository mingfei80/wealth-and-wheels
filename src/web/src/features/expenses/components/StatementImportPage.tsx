import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import { PaymentRowStatus } from '../../../api/generated/client';
import { ChooseFilesButton } from '../../../components/ChooseFilesButton';
import { getNextDay } from '../../../lib/dates';
import { formatDate } from '../../../lib/format';
import { useSpendingAccounts } from '../api/useSpendingAccounts';
import { useCreateStatementImport, usePreviewStatementImport } from '../api/useStatementImport';
import { StatementPreview } from './StatementPreview';

/** Pick an account and its statement files, check the preview, then save. */
export function StatementImportPage() {
  const { data: accounts = [], isSuccess } = useSpendingAccounts();
  const [accountId, setAccountId] = useState('');
  const preview = usePreviewStatementImport();
  const save = useCreateStatementImport();

  // Cash has no statement files.
  const fileAccounts = accounts.filter((account) => account.fileFormat);
  const importedToDate = accounts.find((account) => account.id === accountId)?.importedToDate;
  const error = preview.error ?? save.error;
  const newCount =
    preview.data?.result.rows.filter((row) => row.status === PaymentRowStatus.New).length ?? 0;

  const startAgain = () => {
    preview.reset();
    save.reset();
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Import statements
      </Typography>
      <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
        <TextField
          select
          label="Account"
          value={accountId}
          disabled={save.isPending}
          onChange={(event) => {
            setAccountId(event.target.value);
            startAgain();
          }}
          sx={{ minWidth: 240 }}
        >
          {fileAccounts.map((account) => (
            <MenuItem key={account.id} value={account.id}>
              {account.name}
            </MenuItem>
          ))}
        </TextField>
        <ChooseFilesButton
          isDisabled={!accountId || save.isPending}
          isLoading={preview.isPending}
          onChoose={(files) => {
            startAgain();
            preview.mutate({ spendingAccountId: accountId, files });
          }}
        />
      </Stack>
      {isSuccess && fileAccounts.length === 0 && (
        <Alert severity="info">Add a card or bank account on the Accounts screen first.</Alert>
      )}
      {importedToDate && (
        <Typography>
          Imported up to {formatDate(importedToDate)}. The next file must include{' '}
          {formatDate(getNextDay(importedToDate))}.
        </Typography>
      )}
      <Typography variant="body2" color="text.secondary">
        A payment can reach the bank’s list up to a week late, so a file counts as complete only up
        to 7 days before it was downloaded. Files may overlap: a payment is never saved twice.
      </Typography>
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {save.data && <Alert severity="success">Payments saved: {save.data.savedCount}</Alert>}
      {preview.data && !save.data && (
        <>
          <StatementPreview preview={preview.data.result} />
          <Button
            variant="contained"
            loading={save.isPending}
            sx={{ alignSelf: 'flex-start' }}
            onClick={() => {
              save.mutate(preview.data.request);
            }}
          >
            {newCount > 0 ? `Save ${String(newCount)} new` : 'Mark these dates as imported'}
          </Button>
        </>
      )}
    </Stack>
  );
}
