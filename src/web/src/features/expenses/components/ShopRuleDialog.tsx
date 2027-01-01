import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { PaymentType, type ShopRuleResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useSaveShopRule } from '../api/useShopRules';
import { PAYMENT_TYPE_LABELS } from '../paymentTypeLabels';
import { CategorySelect } from './CategorySelect';

interface ShopRuleDialogProps {
  /** The rule to change. Without an id, it holds the first values of a new one. */
  rule?: Partial<ShopRuleResponse>;
  /** Shown above the fields. */
  info?: string;
  onClose: () => void;
}

export function ShopRuleDialog({ rule, info, onClose }: ShopRuleDialogProps) {
  const save = useSaveShopRule();
  const [type, setType] = useState(rule?.type ?? PaymentType.Spending);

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
          shopName: getValue('shopName') || undefined,
          type,
          // Only spending has this field, so it is undefined for the other types.
          categoryId: getValue('category') || undefined,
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
      <TextField
        name="shopName"
        label="Shop"
        helperText="Optional. Without it, a payment shows the full text on the statement."
        defaultValue={rule?.shopName}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
      <TextField
        select
        label="Type"
        value={type}
        onChange={(event) => {
          setType(PaymentType[event.target.value as keyof typeof PaymentType]);
        }}
      >
        {Object.values(PaymentType).map((value) => (
          <MenuItem key={value} value={value}>
            {PAYMENT_TYPE_LABELS[value]}
          </MenuItem>
        ))}
      </TextField>
      {type === PaymentType.Spending && (
        <CategorySelect name="category" label="Category" defaultValue={rule?.categoryId} />
      )}
    </FormDialog>
  );
}
