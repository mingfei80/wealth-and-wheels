import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import { PaymentType } from '../../../api/generated/client';
import { PAYMENT_TYPE_LABELS } from '../paymentTypeLabels';
import { CategorySelect } from './CategorySelect';

interface SortingFieldsProps {
  /** The first values. */
  values?: { shopName?: string; type?: PaymentType; categoryId?: string };
}

/** The form fields for a shop, a type and, for spending, a category. Read them with `readSorting`. */
export function SortingFields({ values }: SortingFieldsProps) {
  const [type, setType] = useState(values?.type ?? PaymentType.Spending);

  return (
    <>
      <TextField
        name="shopName"
        label="Shop"
        helperText="Optional. Without it, a payment shows the full text on the statement."
        defaultValue={values?.shopName}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
      <TextField
        select
        name="type"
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
        <CategorySelect name="category" label="Category" defaultValue={values?.categoryId} />
      )}
    </>
  );
}
