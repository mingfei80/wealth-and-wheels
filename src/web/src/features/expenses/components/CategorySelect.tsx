import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import { useCategoryOptions } from '../api/useCategories';

interface CategorySelectProps {
  name: string;
  label: string;
  defaultValue?: string;
  /** A category to leave out. */
  exceptId?: string;
}

/** A required form field with every category, as "Food · Groceries". */
export function CategorySelect({ name, label, defaultValue, exceptId }: CategorySelectProps) {
  const categories = useCategoryOptions();

  return (
    // The saved value can only be shown when its category is in the list.
    <TextField
      key={categories ? 'loaded' : 'loading'}
      select
      name={name}
      label={label}
      required
      defaultValue={categories ? (defaultValue ?? '') : ''}
    >
      {categories
        ?.filter((category) => category.id !== exceptId)
        .map((category) => (
          <MenuItem key={category.id} value={category.id}>
            {category.label}
          </MenuItem>
        ))}
    </TextField>
  );
}
