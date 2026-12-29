import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TablePagination from '@mui/material/TablePagination';
import ToggleButton from '@mui/material/ToggleButton';
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { Link } from 'react-router';
import { CurrentGrouping, type CurrentHoldingResponse } from '../../../api/generated/client';
import { useCurrent, type CurrentFilters } from '../api/useCurrent';
import { useRefreshPrices } from '../api/usePrices';
import { AccountSelect } from './AccountSelect';
import { CurrentTable } from './CurrentTable';
import { PricesDialog, type PricedCompany } from './PricesDialog';
import { SellPlanDialog } from './SellPlanDialog';

const PAGE_SIZE = 50;

type CurrencyView = 'pounds' | 'shareCurrency';

/** What is held now: its cost, its value at the last known price, and the result at the planned price. */
export function CurrentPage() {
  const [filters, setFilters] = useState<CurrentFilters>({ groupBy: CurrentGrouping.Company });
  const [page, setPage] = useState(0);
  const [currencyView, setCurrencyView] = useState<CurrencyView>('pounds');
  const isInShareCurrency = currencyView === 'shareCurrency';
  const [editing, setEditing] = useState<CurrentHoldingResponse | null>(null);
  const [pricing, setPricing] = useState<PricedCompany[] | null>(null);
  const refresh = useRefreshPrices();
  const { data: current, isError } = useCurrent({
    ...filters,
    page: page + 1,
    pageSize: PAGE_SIZE,
  });
  // Grouped by account, all holdings fit on one page: the groups are the accounts.
  const { data: accounts } = useCurrent({
    groupBy: CurrentGrouping.Account,
    accountId: filters.accountId,
    page: 1,
    pageSize: 100,
  });
  const withoutPrice = getCompaniesWithoutPrice(
    accounts?.groups.items.flatMap((account) => account.holdings) ?? [],
  );

  const changeFilters = (changed: Partial<CurrentFilters>) => {
    setFilters({ ...filters, ...changed });
    setPage(0);
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Current
      </Typography>
      {isInShareCurrency ? (
        <>
          <Typography color="textSecondary">
            The shares you still hold, at the last known price. Foreign shares are in their own
            currency, so you can compare them with your broker. UK shares, accounts and the total
            stay in pounds.
          </Typography>
          <Typography color="textSecondary">
            % is the unrealised profit ÷ the cost. It leaves out dividends. For foreign shares it
            also leaves out charges and currency gains. “≈” means that the broker only gave a price
            in pounds, so the original price is an estimate from the market rate of that day.
          </Typography>
        </>
      ) : (
        <>
          <Typography color="textSecondary">
            The shares you still hold, at the last known price. Total = unrealised profit + income,
            and % is the total ÷ the cost. Total at plan only counts the holdings with a plan: it is
            their total when you sell at that price, before selling charges.
          </Typography>
          <Typography color="textSecondary">
            Charges are already inside the cost. “≈” is an estimate of a currency charge that some
            brokers hide in their exchange rate, from the market rate of that day.
          </Typography>
        </>
      )}
      <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap' }}>
        <ToggleButtonGroup
          exclusive
          aria-label="Group by"
          value={filters.groupBy}
          onChange={(_event, groupBy: CurrentGrouping | null) => {
            if (groupBy) {
              changeFilters({ groupBy });
            }
          }}
        >
          <ToggleButton value={CurrentGrouping.Company}>By company</ToggleButton>
          <ToggleButton value={CurrentGrouping.Account}>By account</ToggleButton>
        </ToggleButtonGroup>
        <ToggleButtonGroup
          exclusive
          aria-label="Currency"
          value={currencyView}
          onChange={(_event, changed: CurrencyView | null) => {
            if (changed) {
              setCurrencyView(changed);
            }
          }}
        >
          <ToggleButton value="pounds">Pounds</ToggleButton>
          <ToggleButton value="shareCurrency">Share currency</ToggleButton>
        </ToggleButtonGroup>
        <AccountSelect
          value={filters.accountId ?? ''}
          onChange={(event) => {
            changeFilters({ accountId: event.target.value || undefined });
          }}
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">All accounts</MenuItem>
        </AccountSelect>
      </Stack>
      {isError && <Alert severity="error">Your shares can’t be loaded. Please try again.</Alert>}
      {refresh.isError && (
        <Alert
          severity="warning"
          action={
            <Button
              color="inherit"
              size="small"
              loading={refresh.isFetching}
              onClick={() => void refresh.refetch()}
            >
              Try again
            </Button>
          }
        >
          New prices can’t be loaded, so you see the last known ones.
        </Alert>
      )}
      {withoutPrice.length > 0 && (
        <Alert
          severity="info"
          action={
            <Button
              color="inherit"
              size="small"
              onClick={() => {
                setPricing(withoutPrice);
              }}
            >
              Find prices
            </Button>
          }
        >
          Companies without a price: {withoutPrice.length}. They count in the cost and the income,
          but not in the value, the profit, the total and the %.
        </Alert>
      )}
      {current && current.warningCount > 0 && (
        <Alert
          severity="warning"
          action={
            <Button component={Link} to="/trades/company-events" color="inherit" size="small">
              Go to Company events
            </Button>
          }
        >
          Holdings that don’t add up: {current.warningCount}. Their figures may be wrong.
        </Alert>
      )}
      {current && (
        <CurrentTable
          current={current}
          groupBy={filters.groupBy}
          isInShareCurrency={isInShareCurrency}
          onEdit={setEditing}
        />
      )}
      {current && current.groups.totalCount > PAGE_SIZE && (
        <TablePagination
          component="div"
          count={current.groups.totalCount}
          page={page}
          rowsPerPage={PAGE_SIZE}
          rowsPerPageOptions={[PAGE_SIZE]}
          onPageChange={(_event, changed) => {
            setPage(changed);
          }}
        />
      )}
      {editing && (
        <SellPlanDialog
          holding={editing}
          onChangePrice={() => {
            setPricing([editing]);
            setEditing(null);
          }}
          onClose={() => {
            setEditing(null);
          }}
        />
      )}
      {pricing && (
        <PricesDialog
          companies={pricing}
          onClose={() => {
            setPricing(null);
          }}
        />
      )}
    </Stack>
  );
}

/** Each company once, also when several accounts hold it. */
function getCompaniesWithoutPrice(holdings: CurrentHoldingResponse[]): PricedCompany[] {
  const companies = holdings
    .filter((holding) => !holding.price)
    .map((holding) => [holding.securityId, holding] as const);
  return [...new Map(companies).values()].sort((a, b) =>
    a.securityName.localeCompare(b.securityName),
  );
}
