import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import type { ReactNode } from 'react';
import type { AccountFigures } from '../../../api/generated/client';
import { Profit } from '../../../components/Profit';
import { formatMoney, formatPercent } from '../../../lib/format';

/** The figures that matter most: worth now = paid in − taken out + total return. */
export function SummaryCards({ figures }: { figures: AccountFigures }) {
  return (
    <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
      <FigureCard
        label="Worth now"
        value={formatMoney(figures.worthGbp)}
        info={`Shares ${formatMoney(figures.sharesGbp)} · Cash ${formatMoney(figures.cashGbp)}`}
      />
      <FigureCard
        label="Paid in"
        value={formatMoney(figures.paidInGbp)}
        info={`Taken out ${formatMoney(Math.abs(figures.takenOutGbp))}`}
      />
      <FigureCard
        label="Total return"
        value={<Profit amount={figures.returnGbp} />}
        info={
          figures.returnPercent != null &&
          `${formatPercent(figures.returnPercent)} of what you paid in`
        }
      />
    </Stack>
  );
}

interface FigureCardProps {
  label: string;
  value: ReactNode;
  info: ReactNode;
}

function FigureCard({ label, value, info }: FigureCardProps) {
  return (
    <Card variant="outlined" sx={{ flex: 1 }}>
      <CardContent>
        <Typography color="textSecondary">{label}</Typography>
        <Typography variant="h5" component="p">
          {value}
        </Typography>
        <Typography variant="body2" color="textSecondary">
          {info}
        </Typography>
      </CardContent>
    </Card>
  );
}
