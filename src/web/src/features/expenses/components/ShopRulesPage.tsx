import DeleteIcon from '@mui/icons-material/Delete';
import EditIcon from '@mui/icons-material/Edit';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid';
import { useMemo, useState } from 'react';
import { getErrorMessage } from '../../../api/getErrorMessage';
import {
  SortDirection,
  type PaymentType,
  type ShopRuleResponse,
} from '../../../api/generated/client';
import { ChooseFilesButton } from '../../../components/ChooseFilesButton';
import { FormDialog } from '../../../components/FormDialog';
import { formatCount } from '../../../lib/format';
import { useDeleteShopRule, usePreviewShopRules, useShopRules } from '../api/useShopRules';
import { PAYMENT_TYPE_LABELS } from '../paymentTypeLabels';
import { ShopRuleDialog } from './ShopRuleDialog';
import { ShopRuleFileDialog } from './ShopRuleFileDialog';

/** The fields are the names the API sorts by. */
const COLUMNS: GridColDef<ShopRuleResponse>[] = [
  { field: 'matchText', headerName: 'Text on the statement', minWidth: 220, flex: 1 },
  { field: 'shopName', headerName: 'Shop', minWidth: 200, flex: 1 },
  {
    field: 'type',
    headerName: 'Type',
    width: 120,
    valueFormatter: (value: PaymentType) => PAYMENT_TYPE_LABELS[value],
  },
  { field: 'categoryName', headerName: 'Category', width: 240 },
  {
    field: 'paymentCount',
    headerName: 'Payments',
    description: 'How many payments this rule sorts now.',
    type: 'number',
    width: 110,
  },
];

type OpenDialog =
  { kind: 'save'; rule?: ShopRuleResponse } | { kind: 'delete'; rule: ShopRuleResponse };

/** The user's own rules that give a payment its shop, type and category. */
export function ShopRulesPage() {
  const [search, setSearch] = useState('');
  const [paging, setPaging] = useState({ page: 0, pageSize: 25 });
  const [sorting, setSorting] = useState<GridSortModel>([{ field: 'matchText', sort: 'asc' }]);
  const [dialog, setDialog] = useState<OpenDialog | null>(null);
  const [message, setMessage] = useState('');
  const remove = useDeleteShopRule();
  const preview = usePreviewShopRules();

  const sort = sorting.at(0);
  const { data, isFetching, isError } = useShopRules({
    page: paging.page + 1,
    pageSize: paging.pageSize,
    sortBy: sort?.field,
    sortDirection: sort?.sort === 'desc' ? SortDirection.Desc : SortDirection.Asc,
    search: search || undefined,
  });

  const columns = useMemo<GridColDef<ShopRuleResponse>[]>(
    () => [
      ...COLUMNS,
      {
        field: 'actions',
        headerName: '',
        width: 90,
        sortable: false,
        renderCell: ({ row }) => (
          <>
            <IconButton
              size="small"
              aria-label={`Edit ${row.matchText}`}
              onClick={() => {
                setDialog({ kind: 'save', rule: row });
              }}
            >
              <EditIcon fontSize="small" />
            </IconButton>
            <IconButton
              size="small"
              aria-label={`Delete ${row.matchText}`}
              onClick={() => {
                setDialog({ kind: 'delete', rule: row });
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
    remove.reset();
  };

  return (
    <Stack spacing={3}>
      <Stack
        direction="row"
        useFlexGap
        spacing={2}
        sx={{ flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center' }}
      >
        <Typography variant="h4" component="h1">
          Shop rules
        </Typography>
        <Stack direction="row" spacing={2}>
          <ChooseFilesButton
            label="Load a file"
            isMultiple={false}
            isDisabled={false}
            isLoading={preview.isPending}
            onChoose={([file]) => {
              setMessage('');
              if (file) {
                preview.mutate(file);
              }
            }}
          />
          <Button
            variant="contained"
            onClick={() => {
              setDialog({ kind: 'save' });
            }}
          >
            Add rule
          </Button>
        </Stack>
      </Stack>
      <Typography color="text.secondary">
        A rule gives every payment with its text a shop, a type and a category. If two rules fit,
        the text that comes first in the payment wins. Each change sorts all your payments again,
        except those set by hand.
      </Typography>
      <TextField
        type="search"
        label="Search text, shop or category"
        value={search}
        onChange={(event) => {
          setSearch(event.target.value);
          setPaging({ ...paging, page: 0 });
        }}
        sx={{ maxWidth: 320 }}
      />
      {preview.error && <Alert severity="error">{getErrorMessage(preview.error)}</Alert>}
      {message && <Alert severity="success">{message}</Alert>}
      {isError && <Alert severity="error">The rules can’t be loaded. Please try again.</Alert>}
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
        localeText={{ noRowsLabel: 'No rules' }}
        sx={{ minHeight: 300 }}
      />

      {dialog?.kind === 'save' && <ShopRuleDialog rule={dialog.rule} onClose={closeDialog} />}
      {dialog?.kind === 'delete' && (
        <FormDialog
          title={`Delete the rule for ${dialog.rule.matchText}?`}
          submitLabel="Delete"
          error={remove.error}
          isSaving={remove.isPending}
          onClose={closeDialog}
          onSubmit={() => {
            remove.mutate(dialog.rule.id, { onSuccess: closeDialog });
          }}
        >
          <Typography>
            {formatCount(dialog.rule.paymentCount, 'payment')} will go to another rule that fits, or
            back to “to sort”.
          </Typography>
        </FormDialog>
      )}
      {preview.data && (
        <ShopRuleFileDialog
          {...preview.data}
          onClose={preview.reset}
          onLoaded={(result) => {
            setMessage(result);
            preview.reset();
          }}
        />
      )}
    </Stack>
  );
}
