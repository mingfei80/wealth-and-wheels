import Chip from '@mui/material/Chip';
import {
  HistoryGrouping,
  SaleStatus,
  type HistoryFigures,
  type HistoryGroupResponse,
  type HistoryIncomeResponse,
  type HistoryResponse,
  type HistorySaleResponse,
} from '../../../api/generated/client';
import { Charges } from '../../../components/Charges';
import { GroupedTable, type GroupedRow, type TableColumn } from '../../../components/GroupedTable';
import { Profit } from '../../../components/Profit';
import {
  formatCount,
  formatDate,
  formatMoney,
  formatPercent,
  formatShares,
  joinTexts,
} from '../../../lib/format';
import { getLineName, toLineRow } from './holdingLines';
import { SALE_STATUSES } from './saleStatuses';

/** A single buy or dividend has only some of the figures. */
type HistoryCells = Partial<HistoryFigures> & { date?: string };
type HistoryRow = GroupedRow<HistoryCells>;

const COLUMNS: TableColumn<HistoryCells>[] = [
  { label: 'Date', render: ({ date }) => date && formatDate(date) },
  { label: 'Cost', isNumber: true, render: ({ costGbp }) => showMoney(costGbp) },
  { label: 'Received', isNumber: true, render: ({ proceedsGbp }) => showMoney(proceedsGbp) },
  {
    label: 'Charges (included)',
    isNumber: true,
    isQuiet: true,
    render: (figures) => <Charges {...figures} />,
  },
  { label: 'Sale profit', isNumber: true, render: ({ profitGbp }) => showProfit(profitGbp) },
  { label: 'Income', isNumber: true, render: ({ incomeGbp }) => showMoney(incomeGbp) },
  { label: 'Total', isNumber: true, render: ({ totalGbp }) => showProfit(totalGbp) },
  { label: '%', isNumber: true, render: ({ totalPercent }) => formatPercent(totalPercent) },
];

interface HistoryTableProps {
  history: HistoryResponse;
  groupBy: HistoryGrouping;
}

/** Years or companies, then their sales, then what happened to the shares of a sale. */
export function HistoryTable({ history, groupBy }: HistoryTableProps) {
  return (
    <GroupedTable
      nameLabel={groupBy === HistoryGrouping.Company ? 'Company' : 'Year'}
      columns={COLUMNS}
      rows={history.groups.items.map(toGroupRow)}
      total={{ key: 'total', name: 'Total', ...history.total }}
      emptyText="No approved sales"
    />
  );
}

function toGroupRow({ key, name, figures, sales, otherIncome }: HistoryGroupResponse): HistoryRow {
  return {
    key,
    name,
    info: formatCount(figures.saleCount, 'sale'),
    ...figures,
    getRows: () => [...sales.map(toSaleRow), ...otherIncome.map(toIncomeRow)],
  };
}

function toSaleRow(sale: HistorySaleResponse): HistoryRow {
  const isReview = sale.status === SaleStatus.NeedsReview;
  // Empty when a later change means that it isn't a sale any more.
  const hasLines = sale.lines.length > 0;

  return {
    key: sale.id,
    name: sale.securityName,
    info: (
      <>
        {joinTexts(
          sale.accountCode,
          formatShares(sale.quantity),
          formatCount(sale.daysHeld, 'day'),
          sale.isCompanyEvent && 'company event',
          isReview && hasLines && 'the details show the new figures',
        )}{' '}
        {isReview && <Chip size="small" {...SALE_STATUSES[sale.status]} />}
      </>
    ),
    date: sale.saleDate,
    ...sale.figures,
    getRows: hasLines
      ? () => sale.lines.map((line, index) => toLineRow(line, index, sale.securityName))
      : undefined,
  };
}

function toIncomeRow({ accountCode, line }: HistoryIncomeResponse, index: number): HistoryRow {
  return {
    key: `income-${index.toString()}`,
    name: line.securityName,
    info: joinTexts(accountCode, `${getLineName(line.type)} paid when no shares were held`),
    date: line.date,
    incomeGbp: line.amountGbp,
    totalGbp: line.amountGbp,
  };
}

function showMoney(amountGbp: number | undefined) {
  return amountGbp === undefined ? '' : formatMoney(amountGbp, 'GBP');
}

function showProfit(amountGbp: number | undefined) {
  return amountGbp === undefined ? '' : <Profit amountGbp={amountGbp} />;
}
