import Alert from '@mui/material/Alert';
import Chip from '@mui/material/Chip';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import { useState } from 'react';
import {
  ShopRuleRowStatus,
  type ShopRuleFileRequest,
  type ShopRulePreviewRow,
} from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatCount } from '../../../lib/format';
import { useLoadShopRules } from '../api/useShopRules';
import { StatusChips } from './StatusChips';

const STATUSES = {
  [ShopRuleRowStatus.New]: { label: 'New', color: 'success' },
  [ShopRuleRowStatus.Changed]: { label: 'Changed', color: 'warning' },
  [ShopRuleRowStatus.Unchanged]: { label: 'Unchanged', color: 'default' },
  [ShopRuleRowStatus.Skipped]: { label: 'Skipped (no type)', color: 'info' },
  [ShopRuleRowStatus.Problem]: { label: 'Problem', color: 'error' },
} as const;

const COLUMNS: GridColDef<ShopRulePreviewRow>[] = [
  {
    field: 'status',
    headerName: 'Status',
    width: 150,
    renderCell: ({ row }) => <Chip size="small" {...STATUSES[row.status]} />,
  },
  { field: 'matchText', headerName: 'Text on the statement', minWidth: 200, flex: 1 },
  { field: 'shopName', headerName: 'Shop', minWidth: 160, flex: 1 },
  { field: 'type', headerName: 'Type', width: 110 },
  { field: 'categoryName', headerName: 'Category', width: 200 },
  { field: 'message', headerName: 'Message', minWidth: 240, flex: 1 },
  { field: 'lineNumber', headerName: 'Line', type: 'number', width: 60 },
];

interface ShopRuleFileDialogProps {
  request: ShopRuleFileRequest;
  rows: ShopRulePreviewRow[];
  onLoaded: (message: string) => void;
  onClose: () => void;
}

/** What loading a file with shop rules would do, row by row, and a button to do it. */
export function ShopRuleFileDialog({ request, rows, onLoaded, onClose }: ShopRuleFileDialogProps) {
  const load = useLoadShopRules();
  const [shownStatus, setShownStatus] = useState<ShopRuleRowStatus | null>(null);
  const getCount = (status: ShopRuleRowStatus) =>
    rows.filter((row) => row.status === status).length;
  const problemCount = getCount(ShopRuleRowStatus.Problem);
  const saveCount = getCount(ShopRuleRowStatus.New) + getCount(ShopRuleRowStatus.Changed);

  return (
    <FormDialog
      title={`Load ${request.file.name}`}
      submitLabel={`Save ${formatCount(saveCount, 'rule')}`}
      maxWidth="lg"
      error={load.error}
      isSaving={load.isPending}
      onClose={onClose}
      onSubmit={() => {
        load.mutate(request, {
          onSuccess: ({ addedCount, changedCount }) => {
            onLoaded(`Rules added: ${String(addedCount)}, changed: ${String(changedCount)}`);
          },
        });
      }}
    >
      {problemCount > 0 && (
        <Alert severity="error">
          {formatCount(problemCount, 'row')} can’t be saved. Press Problem to see why.
        </Alert>
      )}
      <StatusChips
        statuses={STATUSES}
        rows={rows}
        shownStatus={shownStatus}
        onChange={setShownStatus}
      />
      <DataGrid
        rows={shownStatus ? rows.filter((row) => row.status === shownStatus) : rows}
        columns={COLUMNS}
        getRowId={(row) => row.lineNumber}
        initialState={{ pagination: { paginationModel: { pageSize: 25 } } }}
        pageSizeOptions={[25, 50, 100]}
        disableRowSelectionOnClick
        sx={{ height: '55vh' }}
      />
    </FormDialog>
  );
}
