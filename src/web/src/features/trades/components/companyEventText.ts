import { CompanyEventType, type CompanyEventResponse } from '../../../api/generated/client';
import { formatMoney, formatQuantity } from '../../../lib/format';

export const EVENT_LABELS: Record<CompanyEventType, string> = {
  [CompanyEventType.Split]: 'Split',
  [CompanyEventType.Merger]: 'Merger',
  [CompanyEventType.Buyout]: 'Buyout',
  [CompanyEventType.WriteOff]: 'Write-off',
};

export const EVENT_HELP: Record<CompanyEventType, string> = {
  [CompanyEventType.Split]:
    'Every old share becomes more (or fewer) shares. The cost stays the same.',
  [CompanyEventType.Merger]:
    'The shares become shares of another company. The cost moves with them.',
  [CompanyEventType.Buyout]:
    'The company paid cash for the shares. Counts as a sale in that account.',
  [CompanyEventType.WriteOff]:
    'The shares are worth nothing. Counts as a sale at £0 in every account.',
};

/** "1 → 20 shares", for example. */
export function describeEvent(event: CompanyEventResponse): string {
  switch (event.type) {
    case CompanyEventType.Split:
    case CompanyEventType.Merger:
      return [
        `${formatQuantity(event.sharesBefore ?? 0)} → ${formatQuantity(event.sharesAfter ?? 0)} shares`,
        event.newSecurityName,
      ]
        .filter(Boolean)
        .join(' of ');
    case CompanyEventType.Buyout:
      return [
        event.quantity ? `${formatQuantity(event.quantity)} shares` : 'All shares',
        `${formatMoney(event.amountGbp ?? 0, 'GBP')} in ${event.accountCode ?? ''}`,
      ].join(' for ');
    case CompanyEventType.WriteOff:
      return 'All shares for £0';
  }
}
