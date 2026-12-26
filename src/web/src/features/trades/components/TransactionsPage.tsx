import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridSortModel } from '@mui/x-data-grid';
import { useState } from 'react';
import { SortDirection } from '../../../api/generated/client';
import { useTransactions, type TransactionFilters } from '../api/useTransactions';
import { TRANSACTION_COLUMNS } from './transactionColumns';
import { TransactionDialog } from './TransactionDialog';
import { TransactionFilterBar } from './TransactionFilterBar';

/** Every transaction, newest first. The API filters, sorts and pages. */
export function TransactionsPage() {
  const [isAdding, setIsAdding] = useState(false);
  const [filters, setFilters] = useState<TransactionFilters>({});
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'tradeDate', sort: 'desc' }]);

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
            setIsAdding(true);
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
        columns={TRANSACTION_COLUMNS}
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
      {isAdding && (
        <TransactionDialog
          onClose={() => {
            setIsAdding(false);
          }}
        />
      )}
    </Stack>
  );
}
