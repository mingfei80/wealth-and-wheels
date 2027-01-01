import Alert from '@mui/material/Alert';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useSearchParams } from 'react-router';
import { formatCount, formatMoney } from '../../../lib/format';
import { useMonth } from '../api/useSpending';
import { MonthSelect } from './MonthSelect';
import { MonthTable } from './MonthTable';
import { PeriodPicker } from './PeriodPicker';
import { YearSelect } from './YearSelect';

/** What was spent in one month. The month is in the address, so the Year screen can link to it. */
export function MonthPage() {
  const [search, setSearch] = useSearchParams();
  const { data, isError } = useMonth(search.get('month') ?? undefined);

  const date = new Date(data?.month ?? 0);
  const year = date.getUTCFullYear();
  const month = date.getUTCMonth() + 1;
  const show = (newYear: number, newMonth: number) => {
    setSearch({ month: toDate(newYear, newMonth).slice(0, 7) });
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Month
      </Typography>
      {isError && <Alert severity="error">The month can’t be loaded. Please try again.</Alert>}
      {data && (
        <>
          <PeriodPicker
            unit="month"
            isFirst={data.month === data.firstMonth}
            isLast={data.month === data.lastMonth}
            onMove={(step) => {
              show(year, month + step);
            }}
          >
            <MonthSelect
              month={month}
              isDisabled={(option) =>
                toDate(year, option) < data.firstMonth || toDate(year, option) > data.lastMonth
              }
              onChange={(newMonth) => {
                show(year, newMonth);
              }}
            />
            <YearSelect
              year={year}
              firstYear={new Date(data.firstMonth).getUTCFullYear()}
              lastYear={new Date(data.lastMonth).getUTCFullYear()}
              onChange={(newYear) => {
                show(newYear, month);
              }}
            />
          </PeriodPicker>
          <Typography color="text.secondary">
            {data.usualMonthCount > 0
              ? `“Usual month” is the average of the ${formatCount(data.usualMonthCount, 'month')} before.`
              : 'There are no earlier months to compare with.'}{' '}
            Money in was {formatMoney(data.moneyInGbp)}. It isn’t part of the total.
          </Typography>
          <MonthTable month={data} />
        </>
      )}
    </Stack>
  );
}

/** 2025 and 3 become "2025-03-01". Month 13 is January of the next year. */
function toDate(year: number, month: number): string {
  return new Date(Date.UTC(year, month - 1)).toISOString().slice(0, 10);
}
