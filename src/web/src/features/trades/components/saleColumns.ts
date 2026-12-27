import type { GridColDef } from '@mui/x-data-grid';
import type { SaleResponse } from '../../../api/generated/client';
import { formatDate, formatMoney, formatQuantity } from '../../../lib/format';

const money: Partial<GridColDef<SaleResponse>> = {
  type: 'number',
  width: 110,
  valueFormatter: (value: number) => formatMoney(value, 'GBP'),
};

export const SALE_COLUMNS: GridColDef<SaleResponse>[] = [
  {
    field: 'saleDate',
    headerName: 'Date',
    width: 120,
    valueFormatter: (value: string) => formatDate(value),
  },
  { field: 'accountCode', headerName: 'Account', width: 90 },
  {
    field: 'securityName',
    headerName: 'Company',
    minWidth: 160,
    flex: 1,
    valueGetter: (_value, row) =>
      row.companyEventId ? `${row.securityName} (company event)` : row.securityName,
  },
  {
    field: 'quantity',
    headerName: 'Quantity',
    type: 'number',
    width: 100,
    valueFormatter: (value: number) => formatQuantity(value),
  },
  { ...money, field: 'proceedsGbp', headerName: 'Received' },
  { ...money, field: 'costGbp', headerName: 'Cost' },
  { ...money, field: 'profitGbp', headerName: 'Profit or loss' },
  { field: 'daysHeld', headerName: 'Days', type: 'number', width: 70 },
];
