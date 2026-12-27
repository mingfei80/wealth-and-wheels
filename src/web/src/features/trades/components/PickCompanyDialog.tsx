import Alert from '@mui/material/Alert';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { FormDialog } from '../../../components/FormDialog';
import { useChangeCompany, type CompanyChange } from '../api/useCompanies';
import { SecurityPicker, type SecurityOption } from './SecurityPicker';

interface PickCompanyDialogProps {
  title: string;
  description: string;
  submitLabel: string;
  /** The company that can't be picked. */
  companyId: string;
  getChange: (pickedId: string) => CompanyChange;
  onSaved: () => void;
  onClose: () => void;
}

/** Asks for another company, to move a name to it or to join with it. */
export function PickCompanyDialog({
  title,
  description,
  submitLabel,
  companyId,
  getChange,
  onSaved,
  onClose,
}: PickCompanyDialogProps) {
  const [company, setCompany] = useState<SecurityOption | null>(null);
  const change = useChangeCompany();
  const isSameCompany = company?.id === companyId;

  return (
    <FormDialog
      title={title}
      submitLabel={submitLabel}
      error={change.error}
      isSaving={change.isPending}
      onClose={onClose}
      onSubmit={() => {
        if (company && !isSameCompany) {
          change.mutate(getChange(company.id), { onSuccess: onSaved });
        }
      }}
    >
      <Typography>{description}</Typography>
      <SecurityPicker value={company} onChange={setCompany} isRequired />
      {isSameCompany && <Alert severity="warning">Choose another company.</Alert>}
    </FormDialog>
  );
}
