import Chip from '@mui/material/Chip';
import {
  HistoryGrouping,
  HoldingLineType,
  SaleStatus,
  type HistoryFigures,
  type HistoryGroupResponse,
  type HistoryIncomeResponse,
  type HoldingLineResponse,
  type HistoryResponse,
  type HistorySaleResponse,
} from '../../../api/generated/client';
import { GroupedTable, type GroupedRow, type TableColumn } from '../../../components/GroupedTable';
import { Profit } from '../../../components/Profit';
import {
  formatCount,
  formatDate,
  formatMoney,
  formatPercent,
  formatPrice,
  formatShares,
} from '../../../lib/format';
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
    render: ({ chargesGbp }) => showMoney(chargesGbp),
  },
  { label: 'Sale profit', isNumber: true, render: ({ profitGbp }) => showProfit(profitGbp) },
  { label: 'Income', isNumber: true, render: ({ incomeGbp }) => showMoney(incomeGbp) },
  { label: 'Total', isNumber: true, render: ({ totalGbp }) => showProfit(totalGbp) },
  { label: '%', isNumber: true, render: ({ totalPercent }) => formatPercent(totalPercent) },
];

/** The name of each kind of line, and the column its amount belongs to. */
const LINE_TYPES: Record<HoldingLineType, { name: string; column?: keyof HistoryFigures }> = {
  [HoldingLineType.Buy]: { name: 'Bought', column: 'costGbp' },
  [HoldingLineType.Dividend]: { name: 'Dividend', column: 'incomeGbp' },
  [HoldingLineType.Bonus]: { name: 'Bonus', column: 'incomeGbp' },
  [HoldingLineType.Split]: { name: 'Split into' },
  [HoldingLineType.Merger]: { name: 'Merged into' },
  [HoldingLineType.Sell]: { name: 'Sold', column: 'proceedsGbp' },
  [HoldingLineType.Buyout]: { name: 'Buyout', column: 'proceedsGbp' },
  [HoldingLineType.WriteOff]: { name: 'Written off', column: 'proceedsGbp' },
};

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

function toLineRow(line: HoldingLineResponse, index: number, saleCompany: string): HistoryRow {
  const { name, column } = LINE_TYPES[line.type];
  const { quantity, fullQuantity, unitPrice, priceCurrency } = line;
  const price =
    unitPrice != null && priceCurrency ? ` at ${formatPrice(unitPrice, priceCurrency)}` : '';

  return {
    key: String(index),
    name,
    info: joinTexts(
      // Shares that came from a merger were bought as another company.
      line.securityName !== saleCompany && line.securityName,
      quantity != null && formatShares(quantity, fullQuantity ?? quantity) + price,
      !!line.fullAmountGbp && `part of ${formatMoney(line.fullAmountGbp, 'GBP')}`,
    ),
    date: line.date,
    chargesGbp: line.chargesGbp || undefined,
    ...(column && { [column]: line.amountGbp }),
  };
}

function toIncomeRow({ accountCode, line }: HistoryIncomeResponse, index: number): HistoryRow {
  return {
    key: `income-${index.toString()}`,
    name: line.securityName,
    info: joinTexts(accountCode, `${LINE_TYPES[line.type].name} paid when no shares were held`),
    date: line.date,
    incomeGbp: line.amountGbp,
    totalGbp: line.amountGbp,
  };
}

function joinTexts(...texts: (string | false)[]): string {
  return texts.filter(Boolean).join(' · ');
}

function showMoney(amountGbp: number | undefined) {
  return amountGbp === undefined ? '' : formatMoney(amountGbp, 'GBP');
}

function showProfit(amountGbp: number | undefined) {
  return amountGbp === undefined ? '' : <Profit amountGbp={amountGbp} />;
}
