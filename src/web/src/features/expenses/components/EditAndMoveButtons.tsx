import ArrowDownwardIcon from '@mui/icons-material/ArrowDownward';
import ArrowUpwardIcon from '@mui/icons-material/ArrowUpward';
import EditIcon from '@mui/icons-material/Edit';
import IconButton from '@mui/material/IconButton';

interface EditAndMoveButtonsProps {
  name: string;
  index: number;
  /** How many there are in the list. */
  count: number;
  isSaving: boolean;
  onMove: (toIndex: number) => void;
  onEdit: () => void;
}

/** Up, down and edit, for one item of a list. */
export function EditAndMoveButtons({
  name,
  index,
  count,
  isSaving,
  onMove,
  onEdit,
}: EditAndMoveButtonsProps) {
  return (
    <>
      <IconButton
        size="small"
        aria-label={`Move ${name} up`}
        disabled={isSaving || index === 0}
        onClick={() => {
          onMove(index - 1);
        }}
      >
        <ArrowUpwardIcon fontSize="small" />
      </IconButton>
      <IconButton
        size="small"
        aria-label={`Move ${name} down`}
        disabled={isSaving || index === count - 1}
        onClick={() => {
          onMove(index + 1);
        }}
      >
        <ArrowDownwardIcon fontSize="small" />
      </IconButton>
      <IconButton size="small" aria-label={`Edit ${name}`} onClick={onEdit}>
        <EditIcon fontSize="small" />
      </IconButton>
    </>
  );
}
