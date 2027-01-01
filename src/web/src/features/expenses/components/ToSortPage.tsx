import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid';
import { useMemo, useState } from 'react';
import { SortDirection, type ShopToSortResponse } from '../../../api/generated/client';
import { formatCount, formatDate, formatMoney, joinTexts } from '../../../lib/format';
import { usePaymentsToSort } from '../api/usePayments';
import { ShopRuleDialog } from './ShopRuleDialog';

/** The fields are the names the API sorts by. */
const COLUMNS: GridColDef<ShopToSortResponse>[] = [
  { field: 'matchText', headerName: 'Shop', minWidth: 200, flex: 1 },
  {
    field: 'suggestedCategoryName',
    headerName: 'Suggested category',
    description: 'From shops with the same category in the file.',
    width: 190,
  },
  {
    field: 'paymentCount',
    headerName: 'Payments',
    type: 'number',
    width: 110,
  },
  {
    field: 'amountGbp',
    headerName: 'Money out',
    description: 'Less the money that came in, such as a refund.',
    type: 'number',
    width: 130,
    valueFormatter: (value: number) => formatMoney(value),
  },
  {
    field: 'latestDate',
    headerName: 'Latest',
    width: 120,
    valueFormatter: (value: string) => formatDate(value),
  },
  {
    field: 'latestDescription',
    headerName: 'Latest description',
    minWidth: 200,
    flex: 1,
    sortable: false,
  },
];

/** "SHOP A" becomes "Shop A". A text that already has small letters stays as it is. */
function suggestShopName(text: string): string {
  return text === text.toUpperCase()
    ? text.toLowerCase().replace(/(?<![\p{L}'’])\p{L}/gu, (letter) => letter.toUpperCase())
    : text;
}

/** The spending without a category, one row for each shop. Sorting a shop adds a shop rule. */
export function ToSortPage() {
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'latestDate', sort: 'desc' }]);
  const [shop, setShop] = useState<ShopToSortResponse | null>(null);

  const sort = sorting.at(0);
  const { data, isFetching, isError } = usePaymentsToSort(
    paging.page + 1,
    paging.pageSize,
    sort?.field,
    sort?.sort === 'desc' ? SortDirection.Desc : SortDirection.Asc,
  );

  const columns = useMemo<GridColDef<ShopToSortResponse>[]>(
    () => [
      {
        field: 'actions',
        headerName: '',
        width: 90,
        sortable: false,
        renderCell: ({ row }) => (
          <Button
            size="small"
            aria-label={`Sort ${row.matchText}`}
            onClick={() => {
              setShop(row);
            }}
          >
            Sort
          </Button>
        ),
      },
      ...COLUMNS,
    ],
    [],
  );

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        To sort
      </Typography>
      <Typography color="text.secondary">
        Shops without a category yet. Sorting a shop saves a shop rule, which also sorts its future
        payments. So leave a one-off payment here if the next one could be for something else.
      </Typography>
      {isError && <Alert severity="error">The payments can’t be loaded. Please try again.</Alert>}
      {data && (
        <Typography>
          {joinTexts(
            formatCount(data.shops.totalCount, 'shop'),
            formatCount(data.paymentCount, 'payment'),
            `Out minus in ${formatMoney(data.amountGbp)}`,
          )}
        </Typography>
      )}
      <DataGrid
        rows={data?.shops.items ?? []}
        columns={columns}
        getRowId={(row) => row.matchText}
        rowCount={data?.shops.totalCount ?? 0}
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
        localeText={{ noRowsLabel: 'Nothing to sort' }}
        sx={{ minHeight: 300 }}
      />

      {shop && (
        <ShopRuleDialog
          rule={{
            matchText: shop.matchText,
            shopName: suggestShopName(shop.matchText),
            categoryId: shop.suggestedCategoryId,
          }}
          info={joinTexts(
            formatCount(shop.paymentCount, 'payment'),
            formatMoney(shop.amountGbp),
            `latest: ${shop.latestDescription}, ${formatDate(shop.latestDate)}`,
          )}
          onClose={() => {
            setShop(null);
          }}
        />
      )}
    </Stack>
  );
}
