import type { GridColDef } from '@mui/x-data-grid';
import type { TransactionResponse } from '../../../api/generated/client';
import { formatDate, formatMoney, formatPrice, formatQuantity } from '../../../lib/format';

/** The fields of sortable columns are the names the API sorts by. */
export const TRANSACTION_COLUMNS: GridColDef<TransactionResponse>[] = [
  {
    field: 'tradeDate',
    headerName: 'Date',
    width: 120,
    valueFormatter: (value: string) => formatDate(value),
  },
  {
    field: 'accountCode',
    headerName: 'Account',
    width: 180,
    valueGetter: (_value, row) => `${row.accountCode} · ${row.accountName}`,
  },
  { field: 'type', headerName: 'Type', width: 110 },
  { field: 'securityName', headerName: 'Company', minWidth: 180, flex: 1 },
  {
    field: 'quantity',
    headerName: 'Quantity',
    type: 'number',
    width: 120,
    sortable: false,
    valueFormatter: (value?: number) => (value == null ? '' : formatQuantity(value)),
  },
  {
    field: 'unitPrice',
    headerName: 'Price',
    type: 'number',
    width: 120,
    sortable: false,
    valueFormatter: (value: number | undefined, row) =>
      value == null ? '' : formatPrice(value, row.priceCurrency ?? 'GBP'),
  },
  {
    field: 'displayPriceUsd',
    headerName: 'Price in USD',
    type: 'number',
    width: 120,
    sortable: false,
    valueFormatter: (value?: number) => (value == null ? '' : formatPrice(value, 'USD')),
  },
  {
    field: 'feesGbp',
    headerName: 'Fees',
    type: 'number',
    width: 100,
    sortable: false,
    valueFormatter: (value: number) => formatMoney(value, 'GBP'),
  },
  {
    field: 'amountGbp',
    headerName: 'Amount',
    type: 'number',
    width: 130,
    valueFormatter: (value: number) => formatMoney(value, 'GBP'),
  },
  { field: 'note', headerName: 'Note', width: 200, sortable: false },
];
