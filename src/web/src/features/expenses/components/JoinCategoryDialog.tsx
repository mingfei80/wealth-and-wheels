import Typography from '@mui/material/Typography';
import type { CategoryResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatCount } from '../../../lib/format';
import { useChangeCategories } from '../api/useCategories';
import { CategorySelect } from './CategorySelect';

interface JoinCategoryDialogProps {
  /** The category that is removed. */
  category: CategoryResponse;
  onClose: () => void;
}

export function JoinCategoryDialog({ category, onClose }: JoinCategoryDialogProps) {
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
      <CategorySelect name="into" label="Category to keep" exceptId={category.id} />
      <Typography color="text.secondary">
        {formatCount(category.paymentCount, 'payment')} will move to the category you choose, and “
        {category.name}” is removed. This can’t be undone.
      </Typography>
    </FormDialog>
  );
}
