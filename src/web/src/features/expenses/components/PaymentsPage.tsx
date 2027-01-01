import Alert from '@mui/material/Alert';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid';
import { useState } from 'react';
import { SortDirection, type PaymentResponse } from '../../../api/generated/client';
import { formatCount, formatDate, formatMoney, joinTexts } from '../../../lib/format';
import { usePayments, type PaymentFilters } from '../api/usePayments';
import { PaymentFilterBar } from './PaymentFilterBar';

/** The fields are the names the API sorts by. */
const COLUMNS: GridColDef<PaymentResponse>[] = [
  {
    field: 'paymentDate',
    headerName: 'Date',
    width: 120,
    valueFormatter: (value: string) => formatDate(value),
  },
  { field: 'accountName', headerName: 'Account', width: 220 },
  { field: 'description', headerName: 'Description', minWidth: 240, flex: 1 },
  {
    field: 'sourceCategory',
    headerName: 'Category in the file',
    description: 'What the card or bank calls it. Your own categories come later.',
    width: 260,
  },
  {
    field: 'amountGbp',
    headerName: 'Money out',
    description: 'Money that came in, such as a refund, has a minus sign.',
    type: 'number',
    width: 130,
    valueFormatter: (value: number) => formatMoney(value),
  },
];

/** Every payment, newest first, with the totals of what is shown. The API filters, sorts and pages. */
export function PaymentsPage() {
  const [filters, setFilters] = useState<PaymentFilters>({});
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'paymentDate', sort: 'desc' }]);

  const sort = sorting.at(0);
  const { data, isFetching, isError } = usePayments({
    ...filters,
    page: paging.page + 1,
    pageSize: paging.pageSize,
    sortBy: sort?.field,
    sortDirection: sort?.sort === 'asc' ? SortDirection.Asc : SortDirection.Desc,
  });

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Payments
      </Typography>
      <PaymentFilterBar
        filters={filters}
        onChange={(changed) => {
          setFilters(changed);
          setPaging({ ...paging, page: 0 });
        }}
      />
      {isError && <Alert severity="error">The payments can’t be loaded. Please try again.</Alert>}
      {data && (
        <Typography>
          {joinTexts(
            formatCount(data.payments.totalCount, 'payment'),
            `Money out ${formatMoney(data.moneyOutGbp)}`,
            `Money in ${formatMoney(data.moneyInGbp)}`,
            `Out minus in ${formatMoney(data.moneyOutGbp - data.moneyInGbp)}`,
          )}
        </Typography>
      )}
      <DataGrid
        rows={data?.payments.items ?? []}
        columns={COLUMNS}
        rowCount={data?.payments.totalCount ?? 0}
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
        localeText={{ noRowsLabel: 'No payments' }}
        sx={{ minHeight: 300 }}
      />
    </Stack>
  );
}
