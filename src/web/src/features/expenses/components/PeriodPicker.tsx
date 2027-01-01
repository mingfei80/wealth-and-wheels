import ChevronLeftIcon from '@mui/icons-material/ChevronLeft';
import ChevronRightIcon from '@mui/icons-material/ChevronRight';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import type { ReactNode } from 'react';

interface PeriodPickerProps {
  unit: 'month' | 'year';
  isFirst: boolean;
  isLast: boolean;
  /** Called with -1 or 1. */
  onMove: (step: number) => void;
  /** The lists to pick a month or year from. */
  children: ReactNode;
}

/** The lists to pick a month or year from, with an arrow on each side. */
export function PeriodPicker({ unit, isFirst, isLast, onMove, children }: PeriodPickerProps) {
  return (
    <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
      <IconButton
        aria-label={`Previous ${unit}`}
        disabled={isFirst}
        onClick={() => {
          onMove(-1);
        }}
      >
        <ChevronLeftIcon />
      </IconButton>
      {children}
      <IconButton
        aria-label={`Next ${unit}`}
        disabled={isLast}
        onClick={() => {
          onMove(1);
        }}
      >
        <ChevronRightIcon />
      </IconButton>
    </Stack>
  );
}
