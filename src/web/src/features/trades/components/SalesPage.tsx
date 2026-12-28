import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef } from '@mui/x-data-grid';
import { useMemo, useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import { SaleStatus, type SaleResponse } from '../../../api/generated/client';
import { useChangeSales, useSales, useSaleYears, type SaleFilters } from '../api/useSales';
import { AccountSelect } from './AccountSelect';
import { SALE_COLUMNS } from './saleColumns';
import { SALE_STATUSES } from './saleStatuses';
import { SaleStatusCell } from './SaleStatusCell';
import { SaleYearsTable } from './SaleYearsTable';

/** The profit or loss of every sale. The user approves it, and locks a year when it is finished. */
export function SalesPage() {
  const [filters, setFilters] = useState<SaleFilters>({});
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const sales = useSales({ ...filters, page: paging.page + 1, pageSize: paging.pageSize });
  const { data: years = [], isError: isYearsError } = useSaleYears();
  const { mutate, isPending, error, data: approved } = useChangeSales();

  const changeFilters = (changed: SaleFilters) => {
    setFilters(changed);
    setPaging({ ...paging, page: 0 });
  };

  const columns = useMemo<GridColDef<SaleResponse>[]>(() => {
    const lockedYears = new Set(years.filter((item) => item.isLocked).map((item) => item.year));
    return [
      ...SALE_COLUMNS,
      {
        field: 'status',
        headerName: 'Status',
        width: 200,
        renderCell: ({ row }) => <SaleStatusCell sale={row} />,
      },
      {
        field: 'actions',
        headerName: '',
        width: 100,
        renderCell: ({ row }) => {
          const isApproved = row.status === SaleStatus.Approved;
          // A sale that doesn't add up can't be approved, only taken back.
          const isUndo = isApproved || (row.hasWarning && row.status === SaleStatus.NeedsReview);
          return (
            !lockedYears.has(Number(row.saleDate.slice(0, 4))) &&
            (isUndo || !row.hasWarning) && (
              <Button
                size="small"
                disabled={isPending}
                onClick={() => {
                  const { accountId, transactionId, companyEventId } = row;
                  mutate({
                    kind: isUndo ? 'undo' : 'approve',
                    sale: { accountId, transactionId, companyEventId },
                  });
                }}
              >
                {isUndo ? 'Undo' : 'Approve'}
              </Button>
            )
          );
        },
      },
    ];
  }, [years, isPending, mutate]);

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4" component="h1">
          Sales
        </Typography>
        <Button
          variant="contained"
          loading={isPending}
          disabled={years.every((item) => item.isLocked || item.approvedCount === item.saleCount)}
          onClick={() => {
            mutate({ kind: 'approveAll' });
          }}
        >
          Approve all years
        </Button>
      </Stack>
      <Typography color="text.secondary">
        The cost is the average cost of the shares in that account, including buying fees. Dividends
        aren’t included. If a later change gives other figures, the sale is shown for review. A
        locked year keeps its approved total.
      </Typography>
      {(sales.isError || isYearsError) && (
        <Alert severity="error">The sales can’t be loaded. Please try again.</Alert>
      )}
      {error && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {approved && (
        <Alert severity={approved.skippedCount > 0 ? 'warning' : 'success'}>
          {approved.approvedCount} approved.
          {approved.skippedCount > 0 &&
            ` ${String(approved.skippedCount)} left out: ${approved.problems.join(' ')}`}
        </Alert>
      )}
      <SaleYearsTable
        years={years}
        selectedYear={filters.year}
        isSaving={isPending}
        onSelect={(year) => {
          changeFilters({ ...filters, year });
        }}
        onChange={(change) => {
          mutate(change);
        }}
      />
      <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap' }}>
        <TextField
          select
          label="Year"
          value={filters.year ?? ''}
          onChange={(event) => {
            changeFilters({ ...filters, year: Number(event.target.value) || undefined });
          }}
          sx={{ minWidth: 120 }}
        >
          <MenuItem value="">All years</MenuItem>
          {years.map(({ year }) => (
            <MenuItem key={year} value={year}>
              {year}
            </MenuItem>
          ))}
        </TextField>
        <AccountSelect
          value={filters.accountId ?? ''}
          onChange={(event) => {
            changeFilters({ ...filters, accountId: event.target.value || undefined });
          }}
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">All accounts</MenuItem>
        </AccountSelect>
        <TextField
          select
          label="Status"
          value={filters.status ?? ''}
          onChange={(event) => {
            const status = SaleStatus[event.target.value as keyof typeof SaleStatus];
            changeFilters({ ...filters, status });
          }}
          sx={{ minWidth: 150 }}
        >
          <MenuItem value="">All</MenuItem>
          {Object.values(SaleStatus).map((status) => (
            <MenuItem key={status} value={status}>
              {SALE_STATUSES[status].label}
            </MenuItem>
          ))}
        </TextField>
      </Stack>
      <DataGrid
        rows={sales.data?.items ?? []}
        columns={columns}
        getRowId={(row) => `${row.accountId} ${row.transactionId ?? row.companyEventId ?? ''}`}
        rowCount={sales.data?.totalCount ?? 0}
        loading={sales.isFetching}
        paginationMode="server"
        paginationModel={paging}
        onPaginationModelChange={setPaging}
        pageSizeOptions={[25, 50, 100]}
        disableColumnSorting
        disableColumnFilter
        disableRowSelectionOnClick
        localeText={{ noRowsLabel: 'No sales' }}
        sx={{ minHeight: 300 }}
      />
    </Stack>
  );
}
