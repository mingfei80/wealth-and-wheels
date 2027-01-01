import Link from '@mui/material/Link';
import { Link as RouterLink } from 'react-router';
import type {
  SpendingFigures,
  YearGroupResponse,
  YearResponse,
} from '../../../api/generated/client';
import { GroupedTable, type GroupedRow, type TableColumn } from '../../../components/GroupedTable';
import { formatPounds, MONTH_NAMES } from '../../../lib/format';

/** The categories of each group by month. */
export function YearTable({ year }: { year: YearResponse }) {
  const { groups, toSort, spending } = year;

  return (
    <GroupedTable
      nameLabel="Spending"
      columns={getColumns(year.year)}
      rows={[
        ...groups.map(toGroupRow),
        ...(toSort ? [{ key: 'to sort', name: 'To sort', ...toSort }] : []),
      ]}
      total={{ key: 'total', name: 'Total', ...spending }}
      emptyText="No spending"
    />
  );
}

/** The 12 months, each with a link to the Month screen, then the total and the average. */
function getColumns(year: number): TableColumn<SpendingFigures>[] {
  const months = MONTH_NAMES.map((name, index) => {
    const month = `${year.toString()}-${(index + 1).toString().padStart(2, '0')}`;
    const label = `${name} ${year.toString()}`;
    return {
      label,
      header: (
        <Link component={RouterLink} to={`/expenses/month?month=${month}`} aria-label={label}>
          {name.slice(0, 3)}
        </Link>
      ),
      isNumber: true,
      render: ({ monthsGbp }: SpendingFigures) => formatPounds(monthsGbp[index]),
    };
  });

  return [
    ...months,
    { label: 'Total', isNumber: true, render: ({ totalGbp }) => formatPounds(totalGbp) },
    {
      label: 'Average',
      isNumber: true,
      isQuiet: true,
      render: ({ averageGbp }) => formatPounds(averageGbp),
    },
  ];
}

function toGroupRow({ name, figures, categories }: YearGroupResponse): GroupedRow<SpendingFigures> {
  return {
    key: name,
    name,
    ...figures,
    isOpenAtFirst: true,
    getRows: () =>
      categories.map((category) => ({
        key: category.name,
        name: category.name,
        ...category.figures,
      })),
  };
}
