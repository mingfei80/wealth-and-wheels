import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import type { ShopRuleResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useSaveShopRule } from '../api/useShopRules';
import { readSorting } from '../readSorting';
import { SortingFields } from './SortingFields';

interface ShopRuleDialogProps {
  /** The rule to change. Without an id, it holds the first values of a new one. */
  rule?: Partial<ShopRuleResponse>;
  /** Shown above the fields. */
  info?: string;
  onClose: () => void;
}

export function ShopRuleDialog({ rule, info, onClose }: ShopRuleDialogProps) {
  const save = useSaveShopRule();

  return (
    <FormDialog
      title={rule?.id ? 'Edit shop rule' : 'Add shop rule'}
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const request = {
          id: rule?.id,
          matchText: getValue('matchText'),
          ...readSorting(getValue),
        };
        save.mutate(request, { onSuccess: onClose });
      }}
    >
      {info && <Typography color="text.secondary">{info}</Typography>}
      <TextField
        name="matchText"
        label="Text on the statement"
        helperText="The first words are enough. Capitals don’t matter."
        required
        autoFocus
        defaultValue={rule?.matchText}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
      <SortingFields values={rule} />
    </FormDialog>
  );
}
