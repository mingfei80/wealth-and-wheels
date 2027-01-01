import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import type { CategoryGroupResponse, CategoryResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useChangeCategories } from '../api/useCategories';

interface CategoryDialogProps {
  groups: CategoryGroupResponse[];
  /** The group it is in, or the one to add it to. */
  groupId: string;
  /** The category to change. Leave out to add a new one. */
  category?: CategoryResponse;
  onClose: () => void;
}

export function CategoryDialog({ groups, groupId, category, onClose }: CategoryDialogProps) {
  const change = useChangeCategories();

  return (
    <FormDialog
      title={category ? `Edit ${category.name}` : 'Add category'}
      error={change.error}
      isSaving={change.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = { name: getValue('name'), categoryGroupId: getValue('group') };
        change.mutate({ kind: 'saveCategory', id: category?.id, request }, { onSuccess: onClose });
      }}
    >
      <TextField
        name="name"
        label="Name"
        helperText={category && 'Payments in this category stay in it.'}
        required
        autoFocus
        defaultValue={category?.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
      <TextField select name="group" label="Group" required defaultValue={groupId}>
        {groups.map((group) => (
          <MenuItem key={group.id} value={group.id}>
            {group.name}
          </MenuItem>
        ))}
      </TextField>
    </FormDialog>
  );
}
