import DeleteIcon from '@mui/icons-material/Delete';
import EditIcon from '@mui/icons-material/Edit';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Chip from '@mui/material/Chip';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import { useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import { ReminderStatus, type ReminderResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { Profit } from '../../../components/Profit';
import { formatDate, formatPrice } from '../../../lib/format';
import { useDeleteReminder, useReminders, useSaveReminder } from '../api/useReminders';
import { PriceRefreshAlert } from './PriceRefreshAlert';
import { ReminderDialog } from './ReminderDialog';
import { ReminderDoneDialog } from './ReminderDoneDialog';
import { REMINDER_PLANS } from './reminderPlans';

type OpenDialog =
  | { kind: 'save'; reminder?: ReminderResponse }
  | { kind: 'done' | 'delete'; reminder: ReminderResponse };

const COLUMNS: GridColDef<ReminderResponse>[] = [
  {
    field: 'dueDate',
    headerName: 'Date',
    width: 115,
    renderCell: ({ row }) => <DateCell {...row} />,
  },
  { field: 'securityName', headerName: 'Company', minWidth: 135, flex: 1 },
  {
    field: 'plan',
    headerName: 'Plan',
    width: 120,
    renderCell: ({ row }) =>
      row.plan && <Chip size="small" variant="outlined" label={REMINDER_PLANS[row.plan]} />,
  },
  {
    field: 'text',
    headerName: 'Note',
    minWidth: 220,
    flex: 3,
    renderCell: ({ row }) => (
      <div>
        {row.text}
        {row.comment && (
          <Typography variant="body2" color="textSecondary">
            What I did: {row.comment}
          </Typography>
        )}
      </div>
    ),
  },
];

/** Empty for a company of which no shares are held. */
const PRICE_COLUMNS: GridColDef<ReminderResponse>[] = [
  {
    field: 'price',
    headerName: 'Price now',
    width: 100,
    renderCell: ({ row: { prices } }) =>
      prices?.price != null && (
        <Stack>
          {formatPrice(prices.price, prices.currency)}
          <Profit amount={prices.profitPercent} isPercent />
          {prices.isOld && (
            <Typography variant="caption" color="textSecondary">
              Old price
            </Typography>
          )}
        </Stack>
      ),
  },
  {
    field: 'averagePrice',
    headerName: 'Your average',
    width: 115,
    renderCell: ({ row: { prices } }) =>
      prices?.averagePrice != null &&
      (prices.isAverageEstimated ? '≈ ' : '') + formatPrice(prices.averagePrice, prices.currency),
  },
];

/** Notes with a date, so the user sees in time what is due. Done ones move to the archive. */
export function RemindersPage() {
  const [isDone, setIsDone] = useState(false);
  const [dialog, setDialog] = useState<OpenDialog | null>(null);
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const { data, isFetching, isError } = useReminders({
    isDone,
    shouldIncludePrices: !isDone,
    page: paging.page + 1,
    pageSize: paging.pageSize,
  });
  const save = useSaveReminder();
  const remove = useDeleteReminder();

  const closeDialog = () => {
    setDialog(null);
    remove.reset();
  };

  const actions: GridColDef<ReminderResponse> = {
    field: 'actions',
    headerName: '',
    width: isDone ? 190 : 150,
    renderCell: ({ row }) => (
      <>
        <Button
          size="small"
          onClick={() => {
            if (isDone) {
              save.mutate({ ...row, isDone: false });
            } else {
              setDialog({ kind: 'done', reminder: row });
            }
          }}
        >
          {isDone ? 'Move back' : 'Done'}
        </Button>
        <IconButton
          size="small"
          aria-label="Edit"
          onClick={() => {
            setDialog({ kind: 'save', reminder: row });
          }}
        >
          <EditIcon fontSize="small" />
        </IconButton>
        <IconButton
          size="small"
          aria-label="Delete"
          onClick={() => {
            setDialog({ kind: 'delete', reminder: row });
          }}
        >
          <DeleteIcon fontSize="small" />
        </IconButton>
      </>
    ),
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Reminders
        </Typography>
        <Button
          variant="contained"
          onClick={() => {
            setDialog({ kind: 'save' });
          }}
        >
          Add
        </Button>
      </Stack>
      <Typography color="textSecondary">
        The app can’t warn you while it is closed, so look here when you log in. A reminder stays in
        To do until you press Done, also when its date is past. Your average is for the shares you
        still hold, in all accounts. For foreign shares it leaves out charges. The % is your profit
        or loss at the price now, without dividends.
      </Typography>
      <Tabs
        value={isDone ? 'archive' : 'toDo'}
        onChange={(_event, tab: string) => {
          setIsDone(tab === 'archive');
          setPaging({ ...paging, page: 0 });
        }}
      >
        <Tab value="toDo" label="To do" />
        <Tab value="archive" label="Archive" />
      </Tabs>
      <PriceRefreshAlert />
      {isError && <Alert severity="error">The reminders can’t be loaded. Please try again.</Alert>}
      {save.error && <Alert severity="error">{getErrorMessage(save.error)}</Alert>}
      <DataGrid
        rows={data?.reminders.items ?? []}
        columns={[...COLUMNS, ...(isDone ? [] : PRICE_COLUMNS), actions]}
        rowCount={data?.reminders.totalCount ?? 0}
        loading={isFetching}
        paginationMode="server"
        paginationModel={paging}
        onPaginationModelChange={setPaging}
        pageSizeOptions={[25, 50, 100]}
        // Long notes are shown in full.
        getRowHeight={() => 'auto'}
        disableColumnSorting
        disableColumnFilter
        disableRowSelectionOnClick
        localeText={{ noRowsLabel: isDone ? 'Nothing in the archive' : 'Nothing to do' }}
        sx={{
          minHeight: 300,
          '& .MuiDataGrid-cell': {
            display: 'flex',
            alignItems: 'center',
            minHeight: 52,
            py: 1,
            whiteSpace: 'normal',
            overflowWrap: 'anywhere',
          },
        }}
      />
      {dialog?.kind === 'save' && (
        <ReminderDialog reminder={dialog.reminder} onClose={closeDialog} />
      )}
      {dialog?.kind === 'done' && (
        <ReminderDoneDialog reminder={dialog.reminder} onClose={closeDialog} />
      )}
      {dialog?.kind === 'delete' && (
        <FormDialog
          title="Delete this reminder?"
          submitLabel="Delete"
          error={remove.error}
          isSaving={remove.isPending}
          onClose={closeDialog}
          onSubmit={() => {
            remove.mutate(dialog.reminder.id, { onSuccess: closeDialog });
          }}
        >
          <Typography>{dialog.reminder.text}</Typography>
          <Typography color="textSecondary">This can’t be undone.</Typography>
        </FormDialog>
      )}
    </Stack>
  );
}

/** The colour is never the only sign: overdue and due soon are also words. */
function DateCell({ dueDate, isDateGuess, status }: ReminderResponse) {
  return (
    dueDate && (
      <Stack spacing={0.5} sx={{ alignItems: 'flex-start' }}>
        <span>{formatDate(dueDate)}</span>
        {isDateGuess && (
          <Typography variant="caption" color="textSecondary">
            A guess
          </Typography>
        )}
        {status === ReminderStatus.Overdue && <Chip size="small" color="error" label="Overdue" />}
        {status === ReminderStatus.DueSoon && (
          <Chip size="small" color="warning" label="Due soon" />
        )}
      </Stack>
    )
  );
}
