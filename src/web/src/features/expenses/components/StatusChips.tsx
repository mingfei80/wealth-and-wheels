import Chip, { type ChipProps } from '@mui/material/Chip';
import Stack from '@mui/material/Stack';

interface StatusChipsProps<TStatus extends string> {
  /** In the order to show them. */
  statuses: Record<TStatus, { label: string; color: ChipProps['color'] }>;
  rows: { status: TStatus }[];
  /** Null shows the rows of every status. */
  shownStatus: TStatus | null;
  onChange: (status: TStatus | null) => void;
}

/** How many rows of a preview have each status. Press one to see only its rows. */
export function StatusChips<TStatus extends string>({
  statuses,
  rows,
  shownStatus,
  onChange,
}: StatusChipsProps<TStatus>) {
  return (
    <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
      {(Object.keys(statuses) as TStatus[]).map((status) => (
        <Chip
          key={status}
          color={statuses[status].color}
          variant={status === shownStatus ? 'filled' : 'outlined'}
          label={`${statuses[status].label}: ${String(rows.filter((row) => row.status === status).length)}`}
          aria-pressed={status === shownStatus}
          onClick={() => {
            onChange(status === shownStatus ? null : status);
          }}
        />
      ))}
    </Stack>
  );
}
