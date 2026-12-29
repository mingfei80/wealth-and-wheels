import EditIcon from '@mui/icons-material/Edit';
import Box from '@mui/material/Box';
import Chip from '@mui/material/Chip';
import IconButton from '@mui/material/IconButton';
import Typography from '@mui/material/Typography';
import {
  CurrentGrouping,
  PriceSource,
  type CurrentFigures,
  type CurrentGroupResponse,
  type CurrentHoldingResponse,
  type CurrentResponse,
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
};
type CurrentRow = GroupedRow<CurrentCells>;

interface CurrentTableProps {
  current: CurrentResponse;
  groupBy: CurrentGrouping;
  /** The user wants to change the price or the plan of a holding. */
  onEdit: (holding: CurrentHoldingResponse) => void;
}

/** Companies or accounts, then the shares of a company in an account, then what happened to these shares. */
export function CurrentTable({ current, groupBy, onEdit }: CurrentTableProps) {
  const isByCompany = groupBy === CurrentGrouping.Company;

  return (
    <GroupedTable
      nameLabel={isByCompany ? 'Company' : 'Account'}
      columns={getColumns(onEdit)}
      rows={current.groups.items.map((group) => toGroupRow(group, isByCompany))}
      total={{ key: 'total', name: 'Total', ...current.total }}
      emptyText="No shares held"
    />
  );
}

function getColumns(onEdit: CurrentTableProps['onEdit']): TableColumn<CurrentCells>[] {
  return [
    { label: 'Date', render: ({ date }) => date && formatDate(date) },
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

function toGroupRow(group: CurrentGroupResponse, isByCompany: boolean): CurrentRow {
  const { key, name, figures, holdings } = group;
  const [first] = holdings;

  // A company in a single account doesn't need a line for that account.
  if (isByCompany && first && holdings.length === 1) {
    return { ...toHoldingRow(first, true), key };
  }

  return {
    key,
    name,
    info: isByCompany
      ? formatCount(holdings.length, 'account')
      : formatCount(holdings.length, 'holding'),
    ...figures,
    getRows: () => holdings.map((holding) => toHoldingRow(holding, isByCompany)),
  };
}

function toHoldingRow(holding: CurrentHoldingResponse, isByCompany: boolean): CurrentRow {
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
    getRows: () => holding.lines.map((line, index) => toLineRow(line, index, securityName)),
  };
}

function showMoney(amountGbp: number | null | undefined) {
  return amountGbp == null ? '' : formatMoney(amountGbp, 'GBP');
}

function showProfit(amountGbp: number | null | undefined) {
  return amountGbp == null ? '' : <Profit amountGbp={amountGbp} />;
}
