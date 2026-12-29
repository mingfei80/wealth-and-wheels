import type { AccountFigures, SummaryResponse, YearFigures } from '../../../api/generated/client';
import { Charges } from '../../../components/Charges';
import { GroupedTable, type TableColumn } from '../../../components/GroupedTable';
import { Profit } from '../../../components/Profit';
import { formatMoney, formatPercent } from '../../../lib/format';

const ACCOUNT_COLUMNS: TableColumn<AccountFigures>[] = [
  { label: 'Shares', isNumber: true, render: (row) => formatMoney(row.sharesGbp) },
  { label: 'Cash', isNumber: true, render: (row) => formatMoney(row.cashGbp) },
  { label: 'Worth now', isNumber: true, render: (row) => formatMoney(row.worthGbp) },
  { label: 'Paid in', isNumber: true, render: (row) => formatMoney(row.paidInGbp) },
  { label: 'Taken out', isNumber: true, render: (row) => formatMoney(row.takenOutGbp) },
  { label: 'Total return', isNumber: true, render: (row) => <Profit amount={row.returnGbp} /> },
  { label: '%', isNumber: true, render: (row) => formatPercent(row.returnPercent) },
];

/** What each account is worth, and what it earned. */
export function AccountsTable({ accounts, total }: SummaryResponse) {
  return (
    <GroupedTable
      nameLabel="Account"
      columns={ACCOUNT_COLUMNS}
      rows={accounts.map(({ code, name, figures }) => ({
        key: code,
        name: `${code} · ${name}`,
        ...figures,
      }))}
      total={{ key: 'total', name: 'Total', ...total }}
      emptyText="No accounts"
    />
  );
}

/** The unrealised profit has no year, so it is a line with only a total. */
const YEAR_COLUMNS: TableColumn<Partial<YearFigures>>[] = [
  { label: 'Paid in', isNumber: true, isQuiet: true, render: (row) => formatMoney(row.paidInGbp) },
  {
    label: 'Taken out',
    isNumber: true,
    isQuiet: true,
    render: (row) => formatMoney(row.takenOutGbp),
  },
  {
    label: 'Charges (included)',
    isNumber: true,
    isQuiet: true,
    render: (row) => <Charges {...row} />,
  },
  { label: 'Sale profit', isNumber: true, render: (row) => <Profit amount={row.saleProfitGbp} /> },
  { label: 'Dividends', isNumber: true, render: (row) => formatMoney(row.dividendsGbp) },
  { label: 'Bonuses', isNumber: true, render: (row) => formatMoney(row.bonusesGbp) },
  { label: 'Interest', isNumber: true, render: (row) => formatMoney(row.interestGbp) },
  { label: 'Account fees', isNumber: true, render: (row) => formatMoney(row.accountFeesGbp) },
  { label: 'Total', isNumber: true, render: (row) => <Profit amount={row.totalGbp} /> },
];

/** What the accounts earned in each year. The quiet columns aren’t part of the total. */
export function YearsTable({ years, yearsTotal, unrealisedGbp, total }: SummaryResponse) {
  return (
    <GroupedTable
      nameLabel="Year"
      columns={YEAR_COLUMNS}
      rows={[
        ...(unrealisedGbp === 0
          ? []
          : [
              {
                key: 'unrealised',
                name: 'Unrealised profit',
                info: 'on the shares you still hold',
                totalGbp: unrealisedGbp,
              },
            ]),
        ...years.map(({ year, figures }) => ({
          key: String(year),
          name: String(year),
          ...figures,
        })),
      ]}
      total={{ key: 'total', name: 'Total', ...yearsTotal, totalGbp: total.returnGbp }}
      emptyText="No transactions"
    />
  );
}
