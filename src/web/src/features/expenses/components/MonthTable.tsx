import type {
  MonthCategoryResponse,
  MonthGroupResponse,
  MonthPaymentResponse,
  MonthResponse,
  MonthShopResponse,
} from '../../../api/generated/client';
import { GroupedTable, type GroupedRow, type TableColumn } from '../../../components/GroupedTable';
import { formatCount, formatDate, formatMoney, joinTexts } from '../../../lib/format';

/** A shop or a payment has no usual amount. */
interface MonthCells {
  amountGbp: number;
  usualGbp?: number;
}
type MonthRow = GroupedRow<MonthCells>;

const COLUMNS: TableColumn<MonthCells>[] = [
  { label: 'This month', isNumber: true, render: ({ amountGbp }) => formatMoney(amountGbp) },
  {
    label: 'Usual month',
    isNumber: true,
    isQuiet: true,
    render: ({ usualGbp }) => formatMoney(usualGbp),
  },
];

/** Groups, then their categories, then the shops, then the payments. */
export function MonthTable({ month }: { month: MonthResponse }) {
  const { groups, toSort, spendingGbp, usualGbp } = month;

  return (
    <GroupedTable
      nameLabel="Spending"
      columns={COLUMNS}
      rows={[...groups.map(toGroupRow), ...(toSort ? [toCategoryRow(toSort)] : [])]}
      total={{ key: 'total', name: 'Total', amountGbp: spendingGbp, usualGbp }}
      emptyText="No spending"
    />
  );
}

function toGroupRow({ name, amountGbp, usualGbp, categories }: MonthGroupResponse): MonthRow {
  return {
    key: `group ${name}`,
    name,
    amountGbp,
    usualGbp,
    isOpenAtFirst: true,
    getRows: () => categories.map(toCategoryRow),
  };
}

function toCategoryRow({ name, amountGbp, usualGbp, shops }: MonthCategoryResponse): MonthRow {
  return {
    key: name,
    name,
    amountGbp,
    usualGbp,
    getRows: shops.length > 0 ? () => shops.map(toShopRow) : undefined,
  };
}

function toShopRow({ name, amountGbp, payments }: MonthShopResponse): MonthRow {
  return {
    key: name,
    name,
    info: payments.length > 1 && formatCount(payments.length, 'payment'),
    amountGbp,
    getRows: () => payments.map(toPaymentRow),
  };
}

function toPaymentRow(payment: MonthPaymentResponse): MonthRow {
  return {
    key: payment.id,
    name: formatDate(payment.paymentDate),
    info: joinTexts(payment.description, payment.accountName, payment.note ?? ''),
    amountGbp: payment.amountGbp,
  };
}
