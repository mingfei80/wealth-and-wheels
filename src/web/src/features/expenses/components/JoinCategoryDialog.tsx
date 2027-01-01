import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import type { CategoryGroupResponse, CategoryResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatCount } from '../../../lib/format';
import { useChangeCategories } from '../api/useCategories';

interface JoinCategoryDialogProps {
  groups: CategoryGroupResponse[];
  /** The category that is removed. */
  category: CategoryResponse;
  onClose: () => void;
}

export function JoinCategoryDialog({ groups, category, onClose }: JoinCategoryDialogProps) {
  const change = useChangeCategories();

  return (
    <FormDialog
      title={`Join ${category.name} with`}
      submitLabel="Join"
      error={change.error}
      isSaving={change.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        change.mutate(
          { kind: 'join', id: category.id, intoCategoryId: getValue('into') },
          { onSuccess: onClose },
        );
      }}
    >
      <TextField select name="into" label="Category to keep" required defaultValue="">
        {groups.flatMap((group) =>
          group.categories
            .filter((other) => other.id !== category.id)
            .map((other) => (
              <MenuItem key={other.id} value={other.id}>
                {group.name} · {other.name}
              </MenuItem>
            )),
        )}
      </TextField>
      <Typography color="text.secondary">
        {formatCount(category.paymentCount, 'payment')} will move to the category you choose, and “
        {category.name}” is removed. This can’t be undone.
      </Typography>
    </FormDialog>
  );
}
