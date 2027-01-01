import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import { useCategories } from '../api/useCategories';

interface CategorySelectProps {
  name: string;
  label: string;
  defaultValue?: string;
  /** A category to leave out. */
  exceptId?: string;
}

/** A required form field with every category, as "Food · Groceries". */
export function CategorySelect({ name, label, defaultValue, exceptId }: CategorySelectProps) {
  const { data: groups } = useCategories();

  return (
    // The saved value can only be shown when its category is in the list.
    <TextField
      key={groups ? 'loaded' : 'loading'}
      select
      name={name}
      label={label}
      required
      defaultValue={groups ? (defaultValue ?? '') : ''}
    >
      {groups?.flatMap((group) =>
        group.categories
          .filter((category) => category.id !== exceptId)
          .map((category) => (
            <MenuItem key={category.id} value={category.id}>
              {group.name} · {category.name}
            </MenuItem>
          )),
      )}
    </TextField>
  );
}
