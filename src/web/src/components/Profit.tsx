import Box from '@mui/material/Box';
import { formatProfit } from '../lib/format';

interface ProfitProps {
  amount: number;
  currency?: string;
}

/** A profit in green or a loss in red. The sign is always shown, so the colour is never the only signal. */
export function Profit({ amount, currency = 'GBP' }: ProfitProps) {
  const color = amount < 0 ? 'error.main' : amount > 0 ? 'success.main' : undefined;

  return (
    <Box component="span" sx={{ color }}>
      {formatProfit(amount, currency)}
    </Box>
  );
}
