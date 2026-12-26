import type { BrokerResponse } from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { useSaveBroker } from '../api/useSaveBroker';
import { CodeAndNameFields } from './CodeAndNameFields';

interface BrokerDialogProps {
  /** The broker to change. Leave out to add a new one. */
  broker?: BrokerResponse;
  onClose: () => void;
}

export function BrokerDialog({ broker, onClose }: BrokerDialogProps) {
  const save = useSaveBroker(broker?.id);

  return (
    <FormDialog
      title={broker ? `Edit ${broker.code}` : 'Add broker'}
      error={save.error}
      isSaving={save.isPending}
      onClose={onClose}
      onSubmit={(getValue) => {
        save.mutate({ code: getValue('code'), name: getValue('name') }, { onSuccess: onClose });
      }}
    >
      <CodeAndNameFields exampleCode="T1" current={broker} />
    </FormDialog>
  );
}
