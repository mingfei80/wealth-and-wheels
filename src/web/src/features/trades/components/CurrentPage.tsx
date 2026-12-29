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
import { CurrentGrouping } from '../../../api/generated/client';
import { useCurrent, type CurrentFilters } from '../api/useCurrent';
import { AccountSelect } from './AccountSelect';
import { CurrentTable } from './CurrentTable';

const PAGE_SIZE = 50;

/** What is held now: its cost, and its value at the last known price. */
export function CurrentPage() {
  const [filters, setFilters] = useState<CurrentFilters>({ groupBy: CurrentGrouping.Company });
  const [page, setPage] = useState(0);
  const { data: current, isError } = useCurrent({
    ...filters,
    page: page + 1,
    pageSize: PAGE_SIZE,
  });

  const changeFilters = (changed: Partial<CurrentFilters>) => {
    setFilters({ ...filters, ...changed });
    setPage(0);
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Current
      </Typography>
      <Typography color="textSecondary">
        The shares you still hold, at the last known price. Total = unrealised profit + income, and
        % is the total ÷ the cost.
      </Typography>
      <Typography color="textSecondary">Charges are already inside the cost.</Typography>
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
      {current && <CurrentTable current={current} groupBy={filters.groupBy} />}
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
    </Stack>
  );
}
