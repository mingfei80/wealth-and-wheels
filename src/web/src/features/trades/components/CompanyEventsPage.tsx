import DeleteIcon from '@mui/icons-material/Delete';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import { useMemo, useState } from 'react';
import type { CompanyEventResponse, HoldingResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatDate, formatQuantity } from '../../../lib/format';
import { useCompanyEvents, useDeleteCompanyEvent, useHoldings } from '../api/useCompanyEvents';
import { CompanyEventDialog } from './CompanyEventDialog';
import { describeEvent, EVENT_LABELS } from './companyEventText';
import { HoldingWarnings } from './HoldingWarnings';

const FIRST_PAGE = { page: 0, pageSize: 25 };

const EVENT_COLUMNS: GridColDef<CompanyEventResponse>[] = [
  {
    field: 'effectiveDate',
    headerName: 'Date',
    width: 120,
    valueFormatter: (value: string) => formatDate(value),
  },
  {
    field: 'type',
    headerName: 'Event',
    width: 110,
    valueGetter: (_value, row) => EVENT_LABELS[row.type],
  },
  { field: 'securityName', headerName: 'Company', minWidth: 200, flex: 1 },
  {
    field: 'effect',
    headerName: 'What changed',
    minWidth: 240,
    flex: 1,
    valueGetter: (_value, row) => describeEvent(row),
  },
  { field: 'note', headerName: 'Note', minWidth: 120, flex: 1 },
];

const HOLDING_COLUMNS: GridColDef<HoldingResponse>[] = [
  {
    field: 'accountCode',
    headerName: 'Account',
    minWidth: 200,
    flex: 1,
    valueGetter: (_value, row) => `${row.accountCode} · ${row.accountName}`,
  },
  { field: 'securityName', headerName: 'Company', minWidth: 240, flex: 2 },
  {
    field: 'quantity',
    headerName: 'Shares',
    type: 'number',
    width: 160,
    valueFormatter: (value: number) => formatQuantity(value),
  },
];

/** Splits, mergers, buyouts and write-offs, what still needs one, and the shares held as a result. */
export function CompanyEventsPage() {
  const [adding, setAdding] = useState<{ holding?: HoldingResponse } | null>(null);
  const [deleting, setDeleting] = useState<CompanyEventResponse | null>(null);
  const [eventPaging, setEventPaging] = useState(FIRST_PAGE);
  const [holdingPaging, setHoldingPaging] = useState(FIRST_PAGE);
  const events = useCompanyEvents({ page: eventPaging.page + 1, pageSize: eventPaging.pageSize });
  const holdings = useHoldings({
    page: holdingPaging.page + 1,
    pageSize: holdingPaging.pageSize,
  });
  // Warnings come first, so the first 100 holdings have them all.
  const { data: first } = useHoldings({ page: 1, pageSize: 100 });
  const warnings = (first?.items ?? []).filter((item) => item.oversoldDate ?? item.openPayment);
  const remove = useDeleteCompanyEvent();

  const eventColumns = useMemo<GridColDef<CompanyEventResponse>[]>(
    () => [
      ...EVENT_COLUMNS,
      {
        field: 'actions',
        headerName: '',
        width: 60,
        renderCell: ({ row }) => (
          <IconButton
            size="small"
            aria-label="Delete"
            onClick={() => {
              setDeleting(row);
            }}
          >
            <DeleteIcon fontSize="small" />
          </IconButton>
        ),
      },
    ],
    [],
  );

  const closeDelete = () => {
    setDeleting(null);
    remove.reset();
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Company events
        </Typography>
        <Button
          variant="contained"
          onClick={() => {
            setAdding({});
          }}
        >
          Add
        </Button>
      </Stack>
      <Typography color="text.secondary">
        Your transactions are never changed. An event only changes how the shares are counted. To
        correct an event, delete it and add it again. For a new company name, use Companies.
      </Typography>
      {(events.isError || holdings.isError) && (
        <Alert severity="error">The events can’t be loaded. Please try again.</Alert>
      )}
      <HoldingWarnings
        holdings={warnings}
        onAddEvent={(holding) => {
          setAdding({ holding });
        }}
      />
      <DataGrid
        rows={events.data?.items ?? []}
        columns={eventColumns}
        rowCount={events.data?.totalCount ?? 0}
        loading={events.isFetching}
        paginationMode="server"
        paginationModel={eventPaging}
        onPaginationModelChange={setEventPaging}
        pageSizeOptions={[25, 50, 100]}
        disableColumnSorting
        disableColumnFilter
        disableRowSelectionOnClick
        localeText={{ noRowsLabel: 'No company events' }}
        sx={{ minHeight: 220 }}
      />
      <Typography variant="h5" component="h2">
        Shares held
      </Typography>
      <DataGrid
        rows={holdings.data?.items ?? []}
        columns={HOLDING_COLUMNS}
        getRowId={(row) => `${row.accountId} ${row.securityId}`}
        rowCount={holdings.data?.totalCount ?? 0}
        loading={holdings.isFetching}
        paginationMode="server"
        paginationModel={holdingPaging}
        onPaginationModelChange={setHoldingPaging}
        pageSizeOptions={[25, 50, 100]}
        disableColumnSorting
        disableColumnFilter
        disableRowSelectionOnClick
        localeText={{ noRowsLabel: 'No shares held' }}
        sx={{ minHeight: 220 }}
      />
      {adding && (
        <CompanyEventDialog
          holding={adding.holding}
          openPayments={warnings.filter((item) => item.openPayment)}
          onClose={() => {
            setAdding(null);
          }}
        />
      )}
      {deleting && (
        <FormDialog
          title="Delete this event?"
          submitLabel="Delete"
          error={remove.error}
          isSaving={remove.isPending}
          onClose={closeDelete}
          onSubmit={() => {
            remove.mutate(deleting.id, { onSuccess: closeDelete });
          }}
        >
          <Typography>
            {[
              formatDate(deleting.effectiveDate),
              EVENT_LABELS[deleting.type],
              deleting.securityName,
              describeEvent(deleting),
            ].join(' · ')}
          </Typography>
          <Typography color="text.secondary">The shares go back to what they were.</Typography>
        </FormDialog>
      )}
    </Stack>
  );
}
