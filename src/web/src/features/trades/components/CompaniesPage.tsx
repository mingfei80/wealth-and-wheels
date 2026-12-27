import Alert from '@mui/material/Alert';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid';
import { useState } from 'react';
import { SortDirection, type SecurityResponse } from '../../../api/generated/client';
import { useCompanies } from '../api/useCompanies';
import { CompanyDialog } from './CompanyDialog';

const COLUMNS: GridColDef<SecurityResponse>[] = [
  { field: 'name', headerName: 'Company', minWidth: 260, flex: 1 },
  {
    field: 'otherNames',
    headerName: 'Other names',
    minWidth: 260,
    flex: 2,
    sortable: false,
    valueGetter: (_value, row) =>
      [...new Set(row.otherNames.map((other) => other.name))]
        .filter((name) => name !== row.name)
        .join(' · '),
  },
  { field: 'ticker', headerName: 'Ticker', width: 90, sortable: false },
  { field: 'isin', headerName: 'ISIN', width: 140, sortable: false },
  { field: 'quoteCurrency', headerName: 'Currency', width: 90, sortable: false },
  {
    field: 'transactionCount',
    headerName: 'Transactions',
    type: 'number',
    width: 120,
    sortable: false,
  },
];

/** Every company and fund, with its other names. The API searches, sorts and pages. */
export function CompaniesPage() {
  const [search, setSearch] = useState('');
  const [openId, setOpenId] = useState<string | null>(null);
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'name', sort: 'asc' }]);
  const { data, isFetching, isError } = useCompanies({
    page: paging.page + 1,
    pageSize: paging.pageSize,
    sortDirection: sorting.at(0)?.sort === 'desc' ? SortDirection.Desc : SortDirection.Asc,
    search,
  });
  const openCompany = data?.items.find((company) => company.id === openId);

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Companies
      </Typography>
      <TextField
        label="Search by name, old name, ticker or ISIN"
        value={search}
        onChange={(event) => {
          setSearch(event.target.value);
          setPaging({ ...paging, page: 0 });
        }}
        sx={{ maxWidth: 400 }}
      />
      {isError && <Alert severity="error">The companies can’t be loaded. Please try again.</Alert>}
      <DataGrid
        rows={data?.items ?? []}
        columns={COLUMNS}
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
        onRowClick={({ id }) => {
          setOpenId(String(id));
        }}
        localeText={{ noRowsLabel: 'No companies' }}
        sx={{ minHeight: 300, '& .MuiDataGrid-row': { cursor: 'pointer' } }}
      />
      {openCompany && (
        <CompanyDialog
          key={openCompany.id}
          company={openCompany}
          onClose={() => {
            setOpenId(null);
          }}
        />
      )}
    </Stack>
  );
}
