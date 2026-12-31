import Box from '@mui/material/Box';
import { formatPercent, formatProfit } from '../lib/format';

interface ProfitProps {
  amount: number | null | undefined;
  currency?: string;
  /** The amount is a percentage, not money. */
  isPercent?: boolean;
}

/** A profit in green or a loss in red. The sign is always shown, so the colour is never the only signal. */
export function Profit({ amount, currency = 'GBP', isPercent = false }: ProfitProps) {
  if (amount == null) {
    return null;
  }

  const color = amount < 0 ? 'error.main' : amount > 0 ? 'success.main' : undefined;

  return (
    <Box component="span" sx={{ color }}>
      {isPercent ? formatPercent(amount) : formatProfit(amount, currency)}
    </Box>
  );
}
