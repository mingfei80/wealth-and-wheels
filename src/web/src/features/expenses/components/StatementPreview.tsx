import Alert from '@mui/material/Alert';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import { useState } from 'react';
import {
  PaymentRowStatus,
  type StatementPreviewResponse,
  type StatementPreviewRow,
} from '../../../api/generated/client';
import { formatCount, formatDate, formatMoney } from '../../../lib/format';

const STATUSES = {
  [PaymentRowStatus.New]: { label: 'New', color: 'success' },
  [PaymentRowStatus.AlreadySaved]: { label: 'Already saved', color: 'default' },
  [PaymentRowStatus.TooEarly]: { label: 'Too early', color: 'info' },
  [PaymentRowStatus.Problem]: { label: 'Problem', color: 'error' },
} as const;

const COLUMNS: GridColDef<StatementPreviewRow>[] = [
  {
    field: 'status',
    headerName: 'Status',
    width: 130,
    renderCell: ({ row }) => <Chip size="small" {...STATUSES[row.status]} />,
  },
  {
    field: 'paymentDate',
    headerName: 'Date',
    width: 110,
    valueFormatter: (value?: string) => (value ? formatDate(value) : ''),
  },
  { field: 'description', headerName: 'Description', minWidth: 200, flex: 2 },
  {
    field: 'amountGbp',
    headerName: 'Money out',
    description: 'Money that came in, such as a refund, has a minus sign.',
    type: 'number',
    width: 120,
    valueFormatter: (value?: number) => formatMoney(value),
  },
  {
    field: 'message',
    headerName: 'Message',
    minWidth: 240,
    flex: 2,
    valueGetter: (value: string | undefined, row) =>
      row.status === PaymentRowStatus.TooEarly ? 'Comes from the workbooks.' : value,
  },
  { field: 'lineNumber', headerName: 'Line', type: 'number', width: 60 },
  { field: 'fileName', headerName: 'File', minWidth: 120, flex: 1 },
];

/** What an import would do: the dates it covers, missing dates, and every row with its status. */
export function StatementPreview({ preview }: { preview: StatementPreviewResponse }) {
  const [shownStatus, setShownStatus] = useState<PaymentRowStatus | null>(null);
  const getRows = (status: PaymentRowStatus) => preview.rows.filter((row) => row.status === status);
  const problemCount = getRows(PaymentRowStatus.Problem).length;

  return (
    <Stack spacing={2}>
      <div>
        {preview.files.map((file) => (
          <Typography key={file.name} color="text.secondary">
            {file.name}: complete from {formatDate(file.periodStartDate)} to{' '}
            {formatDate(file.periodEndDate)}
          </Typography>
        ))}
      </div>
      {preview.gaps.map((gap) => (
        <Alert key={gap.afterDate} severity="warning">
          No file covers the days between {formatDate(gap.afterDate)} and{' '}
          {formatDate(gap.beforeDate)}. Import a file for those days too, or some payments may be
          missing. If you paid nothing on those days, rename the file to the dates it covers, such
          as “2025-01-01 till 2025-01-31.csv”, and choose it again.
        </Alert>
      ))}
      {problemCount > 0 && (
        <Alert severity="error">
          {formatCount(problemCount, 'row')} can’t be saved. Press Problem to see why.
        </Alert>
      )}
      <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
        {Object.values(PaymentRowStatus).map((status) => (
          <Chip
            key={status}
            color={STATUSES[status].color}
            variant={status === shownStatus ? 'filled' : 'outlined'}
            label={`${STATUSES[status].label}: ${String(getRows(status).length)}`}
            aria-pressed={status === shownStatus}
            onClick={() => {
              setShownStatus(status === shownStatus ? null : status);
            }}
          />
        ))}
      </Stack>
      <DataGrid
        rows={shownStatus ? getRows(shownStatus) : preview.rows}
        columns={COLUMNS}
        getRowId={(row) => `${row.fileName}:${String(row.lineNumber)}`}
        initialState={{ pagination: { paginationModel: { pageSize: 25 } } }}
        pageSizeOptions={[25, 50, 100]}
        disableRowSelectionOnClick
      />
    </Stack>
  );
}
