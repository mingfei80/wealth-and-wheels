import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import {
  CompanyEventType,
  type CreateCompanyEventRequest,
  type HoldingResponse,
} from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatDate, formatMoney, formatQuantity } from '../../../lib/format';
import { useCreateCompanyEvent, usePreviewCompanyEvent } from '../api/useCompanyEvents';
import { EVENT_HELP, EVENT_LABELS } from './companyEventText';
import { NumberField } from './NumberField';
import { SecurityDialog } from './SecurityDialog';
import { SecurityPicker, type SecurityOption } from './SecurityPicker';

const { Split, Merger, Buyout } = CompanyEventType;

interface CompanyEventDialogProps {
  /** The holding with the warning that this event solves. It fills in what is already known. */
  holding?: HoldingResponse;
  /** Holdings with a payment that no event uses yet. */
  openPayments: HoldingResponse[];
  onClose: () => void;
}

/** Records a company event in two steps: first its effect is shown, then the same event is saved. */
export function CompanyEventDialog({ holding, openPayments, onClose }: CompanyEventDialogProps) {
  const preview = usePreviewCompanyEvent();
  const create = useCreateCompanyEvent();
  const [type, setType] = useState<CompanyEventType>(holding?.openPayment ? Buyout : Split);
  const [security, setSecurity] = useState<SecurityOption | null>(
    holding ? { id: holding.securityId, name: holding.securityName } : null,
  );
  const [newSecurity, setNewSecurity] = useState<SecurityOption | null>(null);
  const [isAddingSecurity, setIsAddingSecurity] = useState(false);
  const payments = openPayments.filter((item) => item.securityId === security?.id);
  const effect = preview.data;

  // After any change the effect must be shown again.
  const forgetEffect = () => {
    preview.reset();
    create.reset();
  };

  return (
    <>
      <FormDialog
        title="Add company event"
        submitLabel={effect ? 'Save' : 'Show the effect'}
        error={preview.error ?? create.error}
        isSaving={preview.isPending || create.isPending}
        onClose={onClose}
        onSubmit={(getValue) => {
          if (!security) {
            return;
          }
          // Fields that aren't shown for this type read as empty, so they aren't sent.
          const getNumber = (field: string) =>
            getValue(field) === '' ? undefined : Number(getValue(field));
          const request: CreateCompanyEventRequest = {
            type,
            securityId: security.id,
            effectiveDate: getValue('effectiveDate'),
            sharesBefore: getNumber('sharesBefore'),
            sharesAfter: getNumber('sharesAfter'),
            newSecurityId: type === Merger ? newSecurity?.id : undefined,
            cashAccountTransactionId: getValue('cashAccountTransactionId') || undefined,
            quantity: getNumber('quantity'),
            note: getValue('note') || undefined,
          };
          // Only what was shown is ever saved. Anything else is shown first.
          if (effect && JSON.stringify(effect.request) === JSON.stringify(request)) {
            create.mutate(request, { onSuccess: onClose });
          } else {
            preview.mutate(request);
          }
        }}
      >
        <TextField
          select
          label="What happened"
          value={type}
          helperText={EVENT_HELP[type]}
          onChange={(event) => {
            setType(CompanyEventType[event.target.value as keyof typeof CompanyEventType]);
            forgetEffect();
          }}
        >
          {Object.values(CompanyEventType).map((option) => (
            <MenuItem key={option} value={option}>
              {EVENT_LABELS[option]}
            </MenuItem>
          ))}
        </TextField>
        <SecurityPicker
          value={security}
          onChange={(picked) => {
            setSecurity(picked);
            forgetEffect();
          }}
          isRequired
        />
        {type === Merger && (
          <Stack spacing={0.5}>
            <SecurityPicker
              label="New company"
              value={newSecurity}
              onChange={(picked) => {
                setNewSecurity(picked);
                forgetEffect();
              }}
              isRequired
            />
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
        {type === Buyout && (
          <TextField
            // A new company has other payments, so the choice starts again.
            key={security?.id}
            select
            name="cashAccountTransactionId"
            label="Payment"
            required
            defaultValue={payments.at(0)?.openPayment?.transactionId ?? ''}
            helperText={
              payments.length === 0
                ? 'No open payment for this company. Add it first as a CompanyPayment transaction.'
                : undefined
            }
            onChange={forgetEffect}
          >
            {payments.map(({ accountCode, openPayment }) => (
              <MenuItem key={openPayment?.transactionId} value={openPayment?.transactionId}>
                {openPayment &&
                  `${accountCode} · ${formatDate(openPayment.date)} · ${formatMoney(openPayment.amountGbp, 'GBP')}`}
              </MenuItem>
            ))}
          </TextField>
        )}
        {/* Typing in any of these fields bubbles up to here. */}
        <Box onChange={forgetEffect}>
          <Stack spacing={2}>
            {(type === Split || type === Merger) && (
              <Stack direction="row" spacing={2}>
                <NumberField name="sharesBefore" label="Old shares" defaultValue={1} required />
                <NumberField name="sharesAfter" label="Became" required />
              </Stack>
            )}
            {type === Buyout && (
              <NumberField
                name="quantity"
                label="Shares bought back"
                helperText="Leave empty for all shares."
              />
            )}
            <TextField
              name="effectiveDate"
              type="date"
              label="Date"
              required
              defaultValue={holding?.openPayment?.date}
              helperText="Counts before the trades of that day."
              slotProps={{ inputLabel: { shrink: true } }}
            />
            <TextField name="note" label="Note" slotProps={{ htmlInput: { maxLength: 500 } }} />
          </Stack>
        </Box>
        {effect && (
          <Alert severity={effect.changes.length === 0 ? 'warning' : 'info'}>
            {effect.changes.length === 0
              ? 'This changes no shares. Check the company and the date.'
              : 'Shares held today:'}
            {effect.changes.map((change) => (
              <Typography key={`${change.accountCode} ${change.securityName}`} variant="body2">
                {change.accountCode} · {change.securityName}:{' '}
                {formatQuantity(change.quantityBefore)} →{' '}
                <strong>{formatQuantity(change.quantityAfter)}</strong>
              </Typography>
            ))}
          </Alert>
        )}
      </FormDialog>

      {/* Outside the form above: submitting this one must not submit that one too. */}
      {isAddingSecurity && (
        <SecurityDialog
          onAdded={(added) => {
            setNewSecurity(added);
            forgetEffect();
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
