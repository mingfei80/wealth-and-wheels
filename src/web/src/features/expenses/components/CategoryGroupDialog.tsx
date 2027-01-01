import TextField from '@mui/material/TextField';
import type { CategoryGroupResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useChangeCategories } from '../api/useCategories';

interface CategoryGroupDialogProps {
  /** The group to rename. Leave out to add a new one. */
  group?: CategoryGroupResponse;
  onClose: () => void;
}

export function CategoryGroupDialog({ group, onClose }: CategoryGroupDialogProps) {
  const change = useChangeCategories();

  return (
    <FormDialog
      title={group ? `Edit ${group.name}` : 'Add group'}
      error={change.error}
      isSaving={change.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        change.mutate(
          { kind: 'saveGroup', id: group?.id, request: { name: getValue('name') } },
          { onSuccess: onClose },
        );
      }}
    >
      <TextField
        name="name"
        label="Name"
        required
        autoFocus
        defaultValue={group?.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
    </FormDialog>
  );
}
