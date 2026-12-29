import Button from '@mui/material/Button';
import Typography from '@mui/material/Typography';
import { PriceSource, type CurrentHoldingResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatDate, formatPrice, formatShares } from '../../../lib/format';
import { useSaveSellPlan } from '../api/useCurrent';
import { NumberField } from './NumberField';

interface SellPlanDialogProps {
  holding: CurrentHoldingResponse;
  /** The user wants to choose where the price comes from. */
  onChangePrice: () => void;
  onClose: () => void;
}

/** Asks for the price at which the user would sell, and shows the price of now. */
export function SellPlanDialog({ holding, onChangePrice, onClose }: SellPlanDialogProps) {
  const save = useSaveSellPlan();
  const { accountId, accountCode, securityId, securityName, price, plan } = holding;
  const currency = price?.currency ?? holding.quoteCurrency;

  return (
    <FormDialog
      title={`${securityName} · ${accountCode}`}
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        const targetPrice = Number(getValue('targetPrice')) || undefined;
        save.mutate({ accountId, securityId, currency, targetPrice }, { onSuccess: onClose });
      }}
    >
      <Typography>{describePrice(holding)}</Typography>
      <Button onClick={onChangePrice} sx={{ alignSelf: 'flex-start' }}>
        {price ? 'Change the price' : 'Find a price'}
      </Button>
      <NumberField
        name="targetPrice"
        label={`Plan to sell at (${currency})`}
        helperText={`The price of one share, for all ${formatShares(holding.quantity)}. The result is before selling charges. Leave it empty for no plan.`}
        // A plan in another currency would be a different price.
        defaultValue={plan?.currency === currency ? plan.targetPrice : ''}
        autoFocus
      />
    </FormDialog>
  );
}

function describePrice({ price, ticker }: CurrentHoldingResponse): string {
  if (!price) {
    return 'There is no price yet.';
  }

  const text = `${formatPrice(price.price, price.currency)} on ${formatDate(price.quotedAt)}`;
  return `Price: ${text} (${price.source === PriceSource.TypedIn ? 'typed in' : (ticker ?? 'live')})`;
}
