import EditIcon from '@mui/icons-material/Edit';
import Box from '@mui/material/Box';
import Chip from '@mui/material/Chip';
import IconButton from '@mui/material/IconButton';
import Typography from '@mui/material/Typography';
import {
  CurrentGrouping,
  HoldingLineType,
  PriceSource,
  type CurrentFigures,
  type CurrentGroupResponse,
  type CurrentHoldingResponse,
  type CurrentResponse,
  type ShareFigures,
} from '../../../api/generated/client';
import { Charges } from '../../../components/Charges';
import { GroupedTable, type GroupedRow, type TableColumn } from '../../../components/GroupedTable';
import { Profit } from '../../../components/Profit';
import {
  formatCount,
  formatDate,
  formatMoney,
  formatPercent,
  formatPrice,
  formatShares,
  joinTexts,
} from '../../../lib/format';
import { toLineRow } from './holdingLines';

/** A single buy or dividend has only some of the figures. */
type CurrentCells = Partial<CurrentFigures> & {
  date?: string;
  /** Only the line of a holding can be edited. */
  holding?: CurrentHoldingResponse;
  /** Accounts and the total don't have these, because they can have several currencies. */
  shareFigures?: Partial<ShareFigures>;
};
type CurrentRow = GroupedRow<CurrentCells>;

interface CurrentView {
  isByCompany: boolean;
  isInShareCurrency: boolean;
}

interface CurrentTableProps {
  current: CurrentResponse;
  groupBy: CurrentGrouping;
  /** Shows foreign shares in their own currency instead of in pounds. */
  isInShareCurrency: boolean;
  /** The user wants to change the price or the plan of a holding. */
  onEdit: (holding: CurrentHoldingResponse) => void;
}

/** Companies or accounts, then the shares of a company in an account, then what happened to these shares. */
export function CurrentTable({ current, groupBy, isInShareCurrency, onEdit }: CurrentTableProps) {
  const isByCompany = groupBy === CurrentGrouping.Company;

  return (
    <GroupedTable
      nameLabel={isByCompany ? 'Company' : 'Account'}
      columns={isInShareCurrency ? SHARE_COLUMNS : getColumns(onEdit)}
      rows={current.groups.items.map((group) =>
        toGroupRow(group, { isByCompany, isInShareCurrency }),
      )}
      total={{ key: 'total', name: 'Total', ...current.total }}
      emptyText="No shares held"
    />
  );
}

const DATE_COLUMN: TableColumn<CurrentCells> = {
  label: 'Date',
  render: ({ date }) => date && formatDate(date),
};

/** Without the income, the charges and the plan, which are only known in pounds. */
const SHARE_COLUMNS: TableColumn<CurrentCells>[] = [
  DATE_COLUMN,
  {
    label: 'Cost',
    isNumber: true,
    render: ({ costGbp, shareFigures }) =>
      shareFigures ? showShareCost(shareFigures) : showMoney(costGbp),
  },
  {
    label: 'Value',
    isNumber: true,
    render: ({ valueGbp, shareFigures }) =>
      shareFigures ? showMoney(shareFigures.value, shareFigures.currency) : showMoney(valueGbp),
  },
  {
    label: 'Unrealised profit',
    isNumber: true,
    render: ({ profitGbp, shareFigures }) =>
      shareFigures ? showProfit(shareFigures.profit, shareFigures.currency) : showProfit(profitGbp),
  },
  {
    label: '%',
    isNumber: true,
    render: ({ shareFigures }) => formatPercent(shareFigures?.percent),
  },
];

function getColumns(onEdit: CurrentTableProps['onEdit']): TableColumn<CurrentCells>[] {
  return [
    DATE_COLUMN,
    { label: 'Cost', isNumber: true, render: ({ costGbp }) => showMoney(costGbp) },
    { label: 'Value', isNumber: true, render: ({ valueGbp }) => showMoney(valueGbp) },
    {
      label: 'Charges (included)',
      isNumber: true,
      isQuiet: true,
      render: (figures) => <Charges {...figures} />,
    },
    {
      label: 'Unrealised profit',
      isNumber: true,
      render: ({ profitGbp }) => showProfit(profitGbp),
    },
    { label: 'Income', isNumber: true, render: ({ incomeGbp }) => showMoney(incomeGbp) },
    { label: 'Total', isNumber: true, render: ({ totalGbp }) => showProfit(totalGbp) },
    { label: '%', isNumber: true, render: ({ totalPercent }) => formatPercent(totalPercent) },
    {
      label: 'Total at plan',
      isNumber: true,
      render: (row) => <PlanCell {...row} onEdit={onEdit} />,
    },
  ];
}

/** What the total would be at the planned price, with a button to change the plan. */
function PlanCell({
  planTotalGbp,
  planPercent,
  holding,
  onEdit,
}: CurrentCells & Pick<CurrentTableProps, 'onEdit'>) {
  const plan = holding?.plan;

  return (
    <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 0.5 }}>
      <div>
        {showProfit(planTotalGbp)}
        <Typography variant="caption" component="div" color="textSecondary">
          {joinTexts(
            formatPercent(planPercent),
            !!plan && `at ${formatPrice(plan.targetPrice, plan.currency)}`,
          )}
        </Typography>
      </div>
      {holding && (
        <IconButton
          size="small"
          aria-label={`Change the price or plan of ${holding.securityName}, ${holding.accountCode}`}
          onClick={() => {
            onEdit(holding);
          }}
        >
          <EditIcon fontSize="small" />
        </IconButton>
      )}
    </Box>
  );
}

function toGroupRow(group: CurrentGroupResponse, view: CurrentView): CurrentRow {
  const { isByCompany } = view;
  const { key, name, figures, shareFigures, holdings } = group;
  const [first] = holdings;

  // A company in a single account doesn't need a line for that account.
  if (isByCompany && first && holdings.length === 1) {
    return { ...toHoldingRow(first, view), key };
  }

  return {
    key,
    name,
    info: isByCompany
      ? formatCount(holdings.length, 'account')
      : formatCount(holdings.length, 'holding'),
    ...figures,
    shareFigures,
    getRows: () => holdings.map((holding) => toHoldingRow(holding, view)),
  };
}

function toHoldingRow(
  holding: CurrentHoldingResponse,
  { isByCompany, isInShareCurrency }: CurrentView,
): CurrentRow {
  const { accountCode, accountId, securityId, securityName, quantity, daysHeld, price } = holding;

  return {
    key: `${accountId} ${securityId}`,
    name: securityName,
    info: (
      <>
        {joinTexts(
          isByCompany && accountCode,
          formatShares(quantity) + (price ? ` at ${formatPrice(price.price, price.currency)}` : ''),
          price?.source === PriceSource.TypedIn && 'typed-in price',
          formatCount(daysHeld, 'day'),
        )}{' '}
        {!price && <Chip size="small" color="warning" label="No price" />}
        {price?.isOld && (
          <Chip size="small" color="warning" label={`Old price: ${formatDate(price.quotedAt)}`} />
        )}
      </>
    ),
    date: holding.openedDate,
    holding,
    ...holding.figures,
    shareFigures: holding.shareFigures,
    getRows: () =>
      isInShareCurrency
        ? toShareLineRows(holding)
        : holding.lines.map((line, index) => toLineRow(line, index, securityName)),
  };
}

/** Leaves out what is only known in pounds: the income, and the full amount of a buy that is partly sold. */
function toShareLineRows({ lines, securityName, shareFigures }: CurrentHoldingResponse) {
  return lines
    .filter(({ type }) => type !== HoldingLineType.Dividend && type !== HoldingLineType.Bonus)
    .map((line, index) => ({
      ...toLineRow({ ...line, fullAmountGbp: undefined }, index, securityName),
      shareFigures: { currency: shareFigures.currency, cost: line.shareCost },
    }));
}

function showShareCost({ cost, currency }: Partial<ShareFigures>) {
  return (cost?.isEstimated ? '≈ ' : '') + showMoney(cost?.amount, currency);
}

function showMoney(amount: number | null | undefined, currency = 'GBP') {
  return amount == null ? '' : formatMoney(amount, currency);
}

function showProfit(amount: number | null | undefined, currency = 'GBP') {
  return amount == null ? '' : <Profit amount={amount} currency={currency} />;
}
