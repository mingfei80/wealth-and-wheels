import Box from '@mui/material/Box';
import { formatProfit } from '../lib/format';

/** A profit in green or a loss in red. The sign is always shown, so the colour is never the only signal. */
export function Profit({ amountGbp }: { amountGbp: number }) {
  const color = amountGbp < 0 ? 'error.main' : amountGbp > 0 ? 'success.main' : undefined;

  return (
    <Box component="span" sx={{ color }}>
      {formatProfit(amountGbp)}
    </Box>
  );
}
