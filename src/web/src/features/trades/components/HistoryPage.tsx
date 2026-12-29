import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TablePagination from '@mui/material/TablePagination';
import TextField from '@mui/material/TextField';
import ToggleButton from '@mui/material/ToggleButton';
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { Link } from 'react-router';
import { HistoryGrouping } from '../../../api/generated/client';
import { formatMoney } from '../../../lib/format';
import { useHistory, type HistoryFilters } from '../api/useHistory';
import { useRefreshPrices } from '../api/usePrices';
import { AccountSelect } from './AccountSelect';
import { HistoryTable } from './HistoryTable';
import { SecurityPicker, type SecurityOption } from './SecurityPicker';

const PAGE_SIZE = 50;

/** What was sold, with the income on those shares, added up by year or by company. */
export function HistoryPage() {
  const [filters, setFilters] = useState<HistoryFilters>({ groupBy: HistoryGrouping.Year });
  const [company, setCompany] = useState<SecurityOption | null>(null);
  const [page, setPage] = useState(0);
  const { data: history, isError } = useHistory({
    ...filters,
    page: page + 1,
    pageSize: PAGE_SIZE,
  });
  // Adds the exchange rates that the estimated charges need.
  useRefreshPrices();
  // The same request as the first view, so it's normally already loaded.
  const { data: allYears } = useHistory({
    groupBy: HistoryGrouping.Year,
    page: 1,
    pageSize: PAGE_SIZE,
  });

  const changeFilters = (changed: Partial<HistoryFilters>) => {
    setFilters({ ...filters, ...changed });
    setPage(0);
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        History
      </Typography>
      <Typography color="textSecondary">
        Approved sales, with the dividends and bonuses their shares earned. This income counts in
        the year of the sale. Total = sale profit + income, and % is the total ÷ the cost.
      </Typography>
      <Typography color="textSecondary">
        Charges are already inside the cost and the received amount. Some brokers hide a currency
        charge in their exchange rate: “≈” is an estimate of it, from the market rate of that day.
      </Typography>
      <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap' }}>
        <ToggleButtonGroup
          exclusive
          aria-label="Group by"
          value={filters.groupBy}
          onChange={(_event, groupBy: HistoryGrouping | null) => {
            if (groupBy) {
              changeFilters({ groupBy });
            }
          }}
        >
          <ToggleButton value={HistoryGrouping.Year}>By year</ToggleButton>
          <ToggleButton value={HistoryGrouping.Company}>By company</ToggleButton>
        </ToggleButtonGroup>
        <TextField
          select
          label="Year"
          value={filters.year ?? ''}
          onChange={(event) => {
            changeFilters({ year: Number(event.target.value) || undefined });
          }}
          sx={{ minWidth: 120 }}
        >
          <MenuItem value="">All years</MenuItem>
          {allYears?.groups.items.map(({ key, name }) => (
            <MenuItem key={key} value={key}>
              {name}
            </MenuItem>
          ))}
        </TextField>
        <AccountSelect
          value={filters.accountId ?? ''}
          onChange={(event) => {
            changeFilters({ accountId: event.target.value || undefined });
          }}
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">All accounts</MenuItem>
        </AccountSelect>
        <SecurityPicker
          value={company}
          onChange={(picked) => {
            setCompany(picked);
            changeFilters({ securityId: picked?.id });
          }}
        />
      </Stack>
      {isError && <Alert severity="error">The history can’t be loaded. Please try again.</Alert>}
      {history && history.waitingCount > 0 && (
        <Alert
          severity="info"
          action={
            <Button component={Link} to="/trades/sales" color="inherit" size="small">
              Go to Sales
            </Button>
          }
        >
          Not included, because they aren’t approved yet: {history.waitingCount}{' '}
          {history.waitingCount === 1 ? 'sale' : 'sales'}.
        </Alert>
      )}
      {history && history.heldIncomeGbp !== 0 && (
        <Alert
          severity="info"
          action={
            <Button component={Link} to="/trades/current" color="inherit" size="small">
              Go to Current
            </Button>
          }
        >
          Not included, because it counts when you sell the shares:{' '}
          {formatMoney(history.heldIncomeGbp, 'GBP')} of dividends and bonuses on shares you still
          hold.
        </Alert>
      )}
      {history && <HistoryTable history={history} groupBy={filters.groupBy} />}
      {history && history.groups.totalCount > PAGE_SIZE && (
        <TablePagination
          component="div"
          count={history.groups.totalCount}
          page={page}
          rowsPerPage={PAGE_SIZE}
          rowsPerPageOptions={[PAGE_SIZE]}
          onPageChange={(_event, changed) => {
            setPage(changed);
          }}
        />
      )}
    </Stack>
  );
}
