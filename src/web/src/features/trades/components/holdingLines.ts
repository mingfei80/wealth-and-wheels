import { HoldingLineType, type HoldingLineResponse } from '../../../api/generated/client';
import { formatMoney, formatPrice, formatShares, joinTexts } from '../../../lib/format';

/** The name of each kind of line, and the column its amount belongs to. */
const LINE_TYPES: Record<
  HoldingLineType,
  { name: string; column?: 'costGbp' | 'incomeGbp' | 'proceedsGbp' }
> = {
  [HoldingLineType.Buy]: { name: 'Bought', column: 'costGbp' },
  [HoldingLineType.Dividend]: { name: 'Dividend', column: 'incomeGbp' },
  [HoldingLineType.Bonus]: { name: 'Bonus', column: 'incomeGbp' },
  [HoldingLineType.Split]: { name: 'Split into' },
  [HoldingLineType.Merger]: { name: 'Merged into' },
  [HoldingLineType.Sell]: { name: 'Sold', column: 'proceedsGbp' },
  [HoldingLineType.Buyout]: { name: 'Buyout', column: 'proceedsGbp' },
  [HoldingLineType.WriteOff]: { name: 'Written off', column: 'proceedsGbp' },
};

export const getLineName = (type: HoldingLineType): string => LINE_TYPES[type].name;

/** One buy, dividend or sale as a row of a grouped table. History and Current show it the same way. */
export function toLineRow(line: HoldingLineResponse, index: number, companyName: string) {
  const { name, column } = LINE_TYPES[line.type];
  const { quantity, fullQuantity, unitPrice, priceCurrency, estimate } = line;
  const price =
    unitPrice != null && priceCurrency ? ` at ${formatPrice(unitPrice, priceCurrency)}` : '';
  const foreignPrice =
    estimate?.foreignPrice != null && estimate.foreignCurrency
      ? ` (${estimate.isPriceEstimated ? '≈ ' : ''}${formatPrice(estimate.foreignPrice, estimate.foreignCurrency)})`
      : '';

  return {
    key: String(index),
    name,
    info: joinTexts(
      // Shares that came from a merger were bought as another company.
      line.securityName !== companyName && line.securityName,
      quantity != null && formatShares(quantity, fullQuantity ?? quantity) + price + foreignPrice,
      !!line.fullAmountGbp && `part of ${formatMoney(line.fullAmountGbp, 'GBP')}`,
    ),
    date: line.date,
    chargesGbp: line.chargesGbp || undefined,
    hiddenChargesGbp: estimate?.hiddenChargesGbp,
    ...(column && { [column]: line.amountGbp }),
  };
}
