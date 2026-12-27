import Alert from '@mui/material/Alert';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import {
  ImportRowStatus,
  type ImportPreviewResponse,
  type PreviewRowResponse,
} from '../../../api/generated/client';
import { formatDate, formatMoney, formatQuantity } from '../../../lib/format';

const STATUSES = {
  [ImportRowStatus.New]: { label: 'New', color: 'success' },
  [ImportRowStatus.AlreadySaved]: { label: 'Already saved', color: 'default' },
  [ImportRowStatus.Problem]: { label: 'Problem', color: 'error' },
  [ImportRowStatus.CompanyEvent]: { label: 'Company event', color: 'info' },
} as const;

const COLUMNS: GridColDef<PreviewRowResponse>[] = [
  {
    field: 'status',
    headerName: 'Status',
    width: 140,
    renderCell: ({ row }) => <Chip size="small" {...STATUSES[row.status]} />,
  },
  {
    field: 'tradeDate',
    headerName: 'Date',
    width: 120,
    valueFormatter: (value?: string) => (value ? formatDate(value) : ''),
  },
  { field: 'type', headerName: 'Type', width: 110 },
  { field: 'securityName', headerName: 'Company', minWidth: 180, flex: 1 },
  {
    field: 'quantity',
    headerName: 'Quantity',
    type: 'number',
    width: 130,
    valueFormatter: (value?: number) => (value == null ? '' : formatQuantity(value)),
  },
  {
    field: 'amountGbp',
    headerName: 'Amount',
    type: 'number',
    width: 130,
    valueFormatter: (value?: number) => (value == null ? '' : formatMoney(value, 'GBP')),
  },
  { field: 'message', headerName: 'Message', minWidth: 250, flex: 2 },
  { field: 'lineNumber', headerName: 'Line', type: 'number', width: 70 },
];

/** What an import would do: the dates it covers, missing dates, and every row with its status. */
export function ImportPreview({ preview }: { preview: ImportPreviewResponse }) {
  return (
    <Stack spacing={2}>
      <div>
        {preview.files.map((file) => (
          <Typography key={file.name} color="text.secondary">
            {file.name}: {formatDate(file.periodStartDate)} to {formatDate(file.periodEndDate)}
          </Typography>
        ))}
      </div>
      {preview.gaps.map((gap) => (
        <Alert key={gap.afterDate} severity="warning">
          Nothing is imported between {formatDate(gap.afterDate)} and {formatDate(gap.beforeDate)}.
          Export those dates too, or some transactions may be missing.
        </Alert>
      ))}
      {preview.missingFiles.map((missing) => (
        <Alert key={missing.kind} severity="warning">
          Also import the {missing.kind.toLowerCase()} files from {formatDate(missing.fromDate)} to{' '}
          {formatDate(missing.toDate)}. These files need them to be complete.
        </Alert>
      ))}
      <Stack direction="row" spacing={1}>
        {Object.values(ImportRowStatus).map((status) => (
          <Chip
            key={status}
            color={STATUSES[status].color}
            variant="outlined"
            label={`${STATUSES[status].label}: ${String(preview.rows.filter((row) => row.status === status).length)}`}
          />
        ))}
      </Stack>
      <DataGrid
        rows={preview.rows}
        columns={COLUMNS}
        getRowId={(row) => `${row.fileName}:${String(row.lineNumber)}`}
        initialState={{ pagination: { paginationModel: { pageSize: 25 } } }}
        pageSizeOptions={[25, 50, 100]}
        disableRowSelectionOnClick
      />
    </Stack>
  );
}
