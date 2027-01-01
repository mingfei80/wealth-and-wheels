import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import { PaymentType } from '../../../api/generated/client';
import { useCategoryOptions } from '../api/useCategories';
import type { PaymentFilters } from '../api/usePayments';
import { useSpendingAccounts } from '../api/useSpendingAccounts';
import { PAYMENT_TYPE_LABELS } from '../paymentTypeLabels';

const TO_SORT = 'toSort';

interface PaymentFilterBarProps {
  filters: PaymentFilters;
  onChange: (filters: PaymentFilters) => void;
}

export function PaymentFilterBar({ filters, onChange }: PaymentFilterBarProps) {
  const { data: accounts = [] } = useSpendingAccounts();
  const categories = useCategoryOptions() ?? [];

  return (
    <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap' }}>
      <TextField
        select
        label="Account"
        value={filters.spendingAccountId ?? ''}
        onChange={(event) => {
          onChange({ ...filters, spendingAccountId: event.target.value || undefined });
        }}
        sx={{ minWidth: 220 }}
      >
        <MenuItem value="">All accounts</MenuItem>
        {accounts.map((account) => (
          <MenuItem key={account.id} value={account.id}>
            {account.name}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        select
        label="Type"
        value={filters.type ?? ''}
        onChange={(event) => {
          const type = PaymentType[event.target.value as keyof typeof PaymentType];
          onChange({ ...filters, type });
        }}
        sx={{ minWidth: 140 }}
      >
        <MenuItem value="">All types</MenuItem>
        {Object.values(PaymentType).map((type) => (
          <MenuItem key={type} value={type}>
            {PAYMENT_TYPE_LABELS[type]}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        select
        label="Category"
        value={filters.isToSort ? TO_SORT : (filters.categoryId ?? '')}
        onChange={({ target: { value } }) => {
          const isToSort = value === TO_SORT || undefined;
          onChange({
            ...filters,
            isToSort,
            categoryId: isToSort ? undefined : value || undefined,
          });
        }}
        sx={{ minWidth: 220 }}
      >
        <MenuItem value="">All categories</MenuItem>
        <MenuItem value={TO_SORT}>To sort (no category yet)</MenuItem>
        {categories.map((category) => (
          <MenuItem key={category.id} value={category.id}>
            {category.label}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        type="search"
        label="Search shop or description"
        value={filters.search ?? ''}
        onChange={(event) => {
          onChange({ ...filters, search: event.target.value || undefined });
        }}
        sx={{ minWidth: 220 }}
      />
      {(['fromDate', 'toDate'] as const).map((field) => (
        <TextField
          key={field}
          type="date"
          label={field === 'fromDate' ? 'From' : 'To'}
          value={filters[field] ?? ''}
          onChange={(event) => {
            onChange({ ...filters, [field]: event.target.value || undefined });
          }}
          slotProps={{ inputLabel: { shrink: true } }}
        />
      ))}
    </Stack>
  );
}
