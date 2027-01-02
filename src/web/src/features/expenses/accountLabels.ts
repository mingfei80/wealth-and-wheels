import type { SpendingAccountType, StatementFormat } from '../../api/generated/client';

export const ACCOUNT_TYPE_LABELS: Record<SpendingAccountType, string> = {
  CreditCard: 'Credit card',
  Bank: 'Bank account',
  Wallet: 'Online wallet',
  Cash: 'Cash',
};

/** The codes stand for a bank or card: the repo never names one (docs/modules/expenses.md). */
export const FILE_FORMAT_LABELS: Record<StatementFormat, string> = {
  E1: 'E1 · credit card, detailed export',
  E2: 'E2 · credit card, one file for each statement',
  E3: 'E3 · bank account, credit and debit columns',
  E4: 'E4 · online wallet, all activity with the balance',
  E5: 'E5 · bank account with a balance (can’t be imported yet)',
  E0: 'E0 · our own simple file (can’t be imported yet)',
};
