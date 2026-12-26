import DeleteIcon from '@mui/icons-material/Delete';
import EditIcon from '@mui/icons-material/Edit';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid';
import { useMemo, useState } from 'react';
import { SortDirection, type TransactionResponse } from '../../../api/generated/client';
import { useTransactions, type TransactionFilters } from '../api/useTransactions';
import { DeleteTransactionDialog } from './DeleteTransactionDialog';
import { TRANSACTION_COLUMNS } from './transactionColumns';
import { TransactionDialog } from './TransactionDialog';
import { TransactionFilterBar } from './TransactionFilterBar';

type OpenDialog =
  | { kind: 'save'; transaction?: TransactionResponse }
  | { kind: 'delete'; transaction: TransactionResponse };

/** Every transaction, newest first. The API filters, sorts and pages. */
export function TransactionsPage() {
  const [dialog, setDialog] = useState<OpenDialog | null>(null);
  const [filters, setFilters] = useState<TransactionFilters>({});
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'tradeDate', sort: 'desc' }]);

  const columns = useMemo<GridColDef<TransactionResponse>[]>(
    () => [
      ...TRANSACTION_COLUMNS,
      {
        field: 'actions',
        headerName: '',
        width: 100,
        sortable: false,
        // Imported rows can't be changed here.
        renderCell: ({ row }) =>
          row.isManual && (
            <>
              <IconButton
                size="small"
                aria-label="Edit"
                onClick={() => {
                  setDialog({ kind: 'save', transaction: row });
                }}
              >
                <EditIcon fontSize="small" />
              </IconButton>
              <IconButton
                size="small"
                aria-label="Delete"
                onClick={() => {
                  setDialog({ kind: 'delete', transaction: row });
                }}
              >
                <DeleteIcon fontSize="small" />
              </IconButton>
            </>
          ),
      },
    ],
    [],
  );

  const closeDialog = () => {
    setDialog(null);
  };

  const sort = sorting.at(0);
  const { data, isFetching, isError } = useTransactions({
    ...filters,
    page: paging.page + 1,
    pageSize: paging.pageSize,
    sortBy: sort?.field,
    sortDirection: sort?.sort === 'asc' ? SortDirection.Asc : SortDirection.Desc,
  });

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Transactions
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
      <TransactionFilterBar
        filters={filters}
        onChange={(changed) => {
          setFilters(changed);
          setPaging({ ...paging, page: 0 });
        }}
      />
      {isError && (
        <Alert severity="error">The transactions can’t be loaded. Please try again.</Alert>
      )}
      <DataGrid
        rows={data?.items ?? []}
        columns={columns}
        rowCount={data?.totalCount ?? 0}
        loading={isFetching}
        paginationMode="server"
        paginationModel={paging}
        onPaginationModelChange={setPaging}
        pageSizeOptions={[25, 50, 100]}
        sortingMode="server"
        sortModel={sorting}
        onSortModelChange={setSorting}
        disableColumnFilter
        disableRowSelectionOnClick
        localeText={{ noRowsLabel: 'No transactions' }}
        sx={{ minHeight: 300 }}
      />
      {dialog?.kind === 'save' && (
        <TransactionDialog transaction={dialog.transaction} onClose={closeDialog} />
      )}
      {dialog?.kind === 'delete' && (
        <DeleteTransactionDialog transaction={dialog.transaction} onClose={closeDialog} />
      )}
    </Stack>
  );
}
