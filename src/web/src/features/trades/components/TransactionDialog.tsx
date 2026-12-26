import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import { PriceUnit, TransactionType, type SecurityResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useCreateTransaction } from '../api/useCreateTransaction';
import { AccountSelect } from './AccountSelect';
import { NumberField } from './NumberField';
import { SecurityDialog } from './SecurityDialog';
import { SecurityPicker } from './SecurityPicker';

const { Buy, Sell, Dividend, Bonus } = TransactionType;

/** Adds a transaction by hand. The fields depend on its type. */
export function TransactionDialog({ onClose }: { onClose: () => void }) {
  const create = useCreateTransaction();
  const [type, setType] = useState<TransactionType>(Buy);
  const [security, setSecurity] = useState<SecurityResponse | null>(null);
  const [isAddingSecurity, setIsAddingSecurity] = useState(false);

  const isTrade = type === Buy || type === Sell;
  const hasSecurity = isTrade || type === Dividend || type === Bonus;

  return (
    <>
      <FormDialog
        title="Add transaction"
        error={create.error}
        isSaving={create.isPending}
        onClose={onClose}
        onSubmit={(getValue) => {
          // Fields that aren't shown for this type read as empty, so they aren't sent.
          const getNumber = (field: string) =>
            getValue(field) === '' ? undefined : Number(getValue(field));
          const price = getNumber('unitPrice');
          const unit = PriceUnit[getValue('priceUnit') as keyof typeof PriceUnit];

          const request = {
            accountId: getValue('accountId'),
            type,
            tradeDate: getValue('tradeDate'),
            securityId: hasSecurity ? security?.id : undefined,
            quantity: getNumber('quantity'),
            unitPrice: price === undefined ? undefined : { amount: price, unit },
            displayPriceUsd: getNumber('displayPriceUsd'),
            feesGbp: getNumber('feesGbp'),
            amountGbp: Number(getValue('amountGbp')),
            note: getValue('note') || undefined,
          };
          create.mutate(request, { onSuccess: onClose });
        }}
      >
        <AccountSelect name="accountId" required defaultValue="" />
        <TextField
          select
          label="Type"
          value={type}
          onChange={(event) => {
            setType(TransactionType[event.target.value as keyof typeof TransactionType]);
          }}
        >
          {Object.values(TransactionType).map((option) => (
            <MenuItem key={option} value={option}>
              {option}
            </MenuItem>
          ))}
        </TextField>
        <TextField
          name="tradeDate"
          type="date"
          label="Date"
          required
          slotProps={{ inputLabel: { shrink: true } }}
        />
        {hasSecurity && (
          <Stack spacing={0.5}>
            <SecurityPicker value={security} onChange={setSecurity} isRequired={type !== Bonus} />
            <Button
              size="small"
              sx={{ alignSelf: 'flex-start' }}
              onClick={() => {
                setIsAddingSecurity(true);
              }}
            >
              Add a new company
            </Button>
          </Stack>
        )}
        {isTrade && (
          <>
            <NumberField name="quantity" label="Quantity" required />
            <Stack direction="row" spacing={2}>
              <NumberField name="unitPrice" label="Price per share" helperText="Optional" />
              <TextField
                select
                name="priceUnit"
                label="Price is in"
                defaultValue={PriceUnit.Pounds}
                sx={{ minWidth: 120 }}
              >
                {Object.values(PriceUnit).map((unit) => (
                  <MenuItem key={unit} value={unit}>
                    {unit}
                  </MenuItem>
                ))}
              </TextField>
            </Stack>
            <NumberField
              name="displayPriceUsd"
              label="Price in USD"
              helperText="Optional. For display only."
            />
            <NumberField
              name="feesGbp"
              label="Fees in £"
              helperText="Optional. Already included in the total."
            />
          </>
        )}
        <NumberField
          name="amountGbp"
          label="Total in £"
          helperText="What was paid or received, after fees. Always positive."
          required
        />
        <TextField name="note" label="Note" slotProps={{ htmlInput: { maxLength: 500 } }} />
      </FormDialog>

      {/* Outside the form above: submitting this one must not submit that one too. */}
      {isAddingSecurity && (
        <SecurityDialog
          onAdded={(added) => {
            setSecurity(added);
            setIsAddingSecurity(false);
          }}
          onClose={() => {
            setIsAddingSecurity(false);
          }}
        />
      )}
    </>
  );
}
