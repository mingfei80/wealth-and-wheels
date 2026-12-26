import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import { ImportRowStatus } from '../../../api/generated/client';
import { useCreateImport, usePreviewImport } from '../api/useImport';
import { AccountSelect } from './AccountSelect';
import { ImportPreview } from './ImportPreview';

/** Pick an account and its files, check the preview, then save. */
export function ImportPage() {
  const [accountId, setAccountId] = useState('');
  const preview = usePreviewImport();
  const save = useCreateImport();

  const error = preview.error ?? save.error;
  const newCount =
    preview.data?.result.rows.filter((row) => row.status === ImportRowStatus.New).length ?? 0;

  const startAgain = () => {
    preview.reset();
    save.reset();
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Import
      </Typography>
      <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
        <AccountSelect
          value={accountId}
          disabled={save.isPending}
          onChange={(event) => {
            setAccountId(event.target.value);
            startAgain();
          }}
          sx={{ minWidth: 240 }}
        />
        <Button
          component="label"
          variant="outlined"
          disabled={!accountId || save.isPending}
          loading={preview.isPending}
        >
          Choose files
          <input
            hidden
            type="file"
            accept=".csv"
            multiple
            onChange={(event) => {
              const files = [...(event.target.files ?? [])];
              // Lets the same file be chosen again.
              event.target.value = '';
              if (files.length > 0) {
                startAgain();
                preview.mutate({ accountId, files });
              }
            }}
          />
        </Button>
      </Stack>
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {save.data && <Alert severity="success">Transactions saved: {save.data.savedCount}</Alert>}
      {preview.data && !save.data && (
        <>
          <ImportPreview preview={preview.data.result} />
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
