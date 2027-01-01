import type { PaymentType } from '../../api/generated/client';

export const PAYMENT_TYPE_LABELS: Record<PaymentType, string> = {
  Spending: 'Spending',
  MoneyIn: 'Money in',
  Moved: 'Moved',
  Investment: 'Investment',
  Betting: 'Betting',
};
