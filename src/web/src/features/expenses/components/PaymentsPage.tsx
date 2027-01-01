import EditIcon from '@mui/icons-material/Edit';
import Alert from '@mui/material/Alert';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid';
import { useMemo, useState } from 'react';
import { PaymentType, SortDirection, type PaymentResponse } from '../../../api/generated/client';
import { formatCount, formatDate, formatMoney, joinTexts } from '../../../lib/format';
import { usePayments, type PaymentFilters } from '../api/usePayments';
import { PAYMENT_TYPE_LABELS } from '../paymentTypeLabels';
import { PaymentDialog } from './PaymentDialog';
import { PaymentFilterBar } from './PaymentFilterBar';

/** The fields are the names the API sorts by. */
const COLUMNS: GridColDef<PaymentResponse>[] = [
  {
    field: 'paymentDate',
    headerName: 'Date',
    width: 120,
    valueFormatter: (value: string) => formatDate(value),
  },
  {
    field: 'shopName',
    headerName: 'Shop',
    description: 'Without a shop name, it is the text on the statement.',
    minWidth: 180,
    flex: 1,
    valueGetter: (value: string | undefined, row) => value ?? row.description,
  },
  {
    field: 'type',
    headerName: 'Type',
    width: 110,
    valueFormatter: (value: PaymentType) => PAYMENT_TYPE_LABELS[value],
  },
  {
    field: 'categoryName',
    headerName: 'Category',
    description: 'Only spending has a category.',
    width: 200,
    valueGetter: (value: string | undefined, row) =>
      value ?? (row.type === PaymentType.Spending ? 'To sort' : ''),
  },
  {
    field: 'amountGbp',
    headerName: 'Money out',
    description: 'Money that came in, such as a refund, has a minus sign.',
    type: 'number',
    width: 130,
    valueFormatter: (value: number) => formatMoney(value),
  },
  { field: 'description', headerName: 'Description', minWidth: 200, flex: 1 },
  { field: 'accountName', headerName: 'Account', width: 180 },
  { field: 'note', headerName: 'Note', width: 220, sortable: false },
  {
    field: 'sourceCategory',
    headerName: 'Category in the file',
    description: 'What the card or bank calls it.',
    width: 260,
  },
];

/** Every payment, newest first, with the totals of what is shown. The API filters, sorts and pages. */
export function PaymentsPage() {
  const [filters, setFilters] = useState<PaymentFilters>({});
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'paymentDate', sort: 'desc' }]);

  const [payment, setPayment] = useState<PaymentResponse | null>(null);

  const sort = sorting.at(0);
  const { data, isFetching, isError } = usePayments({
    ...filters,
    page: paging.page + 1,
    pageSize: paging.pageSize,
    sortBy: sort?.field,
    sortDirection: sort?.sort === 'asc' ? SortDirection.Asc : SortDirection.Desc,
  });

  const columns = useMemo<GridColDef<PaymentResponse>[]>(
    () => [
      {
        field: 'actions',
        headerName: '',
        description: 'The pencil is blue if the payment is set by hand.',
        width: 60,
        sortable: false,
        renderCell: ({ row }) => (
          <IconButton
            size="small"
            color={row.isSetByHand ? 'primary' : 'default'}
            aria-label={`Change ${row.shopName ?? row.description}${row.isSetByHand ? ', set by hand' : ''}`}
            onClick={() => {
              setPayment(row);
            }}
          >
            <EditIcon fontSize="small" />
          </IconButton>
        ),
      },
      ...COLUMNS,
    ],
    [],
  );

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
        columns={columns}
        // The column menu can show it again.
        initialState={{ columns: { columnVisibilityModel: { sourceCategory: false } } }}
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

      {payment && (
        <PaymentDialog
          payment={payment}
          onClose={() => {
            setPayment(null);
          }}
        />
      )}
    </Stack>
  );
}
