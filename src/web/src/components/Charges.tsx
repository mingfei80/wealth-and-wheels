import Typography from '@mui/material/Typography';
import { formatMoney } from '../lib/format';

interface ChargesProps {
  chargesGbp?: number;
  /** An estimate of a currency charge that a broker doesn't list. */
  hiddenChargesGbp?: number;
}

/** The known charges, and below them an estimate of the hidden ones: "≈ £4.10". */
export function Charges({ chargesGbp, hiddenChargesGbp }: ChargesProps) {
  return (
    <>
      {chargesGbp !== undefined && formatMoney(chargesGbp, 'GBP')}
      {!!hiddenChargesGbp && (
        <Typography variant="caption" component="div">
          ≈ {formatMoney(hiddenChargesGbp, 'GBP')}
        </Typography>
      )}
    </>
  );
}
