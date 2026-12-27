import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import type { HoldingResponse } from '../../../api/generated/client';
import { formatDate, formatMoney } from '../../../lib/format';

interface HoldingWarningsProps {
  holdings: HoldingResponse[];
  onAddEvent: (holding: HoldingResponse) => void;
}

/** What doesn't add up: more shares sold than held, or a payment while the shares are still counted. */
export function HoldingWarnings({ holdings, onAddEvent }: HoldingWarningsProps) {
  return (
    <Stack spacing={1}>
      {holdings.map((holding) => (
        <Alert
          key={`${holding.accountId} ${holding.securityId}`}
          severity="warning"
          action={
            <Button
              color="inherit"
              size="small"
              onClick={() => {
                onAddEvent(holding);
              }}
            >
              Add event
            </Button>
          }
        >
          <strong>
            {holding.accountCode} · {holding.securityName}
          </strong>
          {holding.openPayment && (
            <div>
              The company paid {formatMoney(holding.openPayment.amountGbp, 'GBP')} on{' '}
              {formatDate(holding.openPayment.date)}, but no event says which shares it was for.
            </div>
          )}
          {holding.oversoldDate && (
            <div>
              More shares were sold than held on {formatDate(holding.oversoldDate)}. A split, a
              merger or an import is probably missing.
            </div>
          )}
        </Alert>
      ))}
    </Stack>
  );
}
