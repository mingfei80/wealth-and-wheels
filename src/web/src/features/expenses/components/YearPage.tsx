import Alert from '@mui/material/Alert';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { formatMoney } from '../../../lib/format';
import { useYear } from '../api/useSpending';
import { PeriodPicker } from './PeriodPicker';
import { YearSelect } from './YearSelect';
import { YearTable } from './YearTable';

/** What was spent in one year, by category and month. */
export function YearPage() {
  const [year, setYear] = useState<number>();
  const { data, isError } = useYear(year);

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Year
      </Typography>
      {isError && <Alert severity="error">The year can’t be loaded. Please try again.</Alert>}
      {data && (
        <>
          <PeriodPicker
            unit="year"
            isFirst={data.year === data.firstYear}
            isLast={data.year === data.lastYear}
            onMove={(step) => {
              setYear(data.year + step);
            }}
          >
            <YearSelect
              year={data.year}
              firstYear={data.firstYear}
              lastYear={data.lastYear}
              onChange={setYear}
            />
          </PeriodPicker>
          <Typography color="text.secondary">
            Click a month to see its shops and payments. Each amount is rounded to whole pounds.
            Money in was {formatMoney(data.moneyInGbp)}. It isn’t part of the total.
          </Typography>
          <YearTable year={data} />
        </>
      )}
    </Stack>
  );
}
