import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import { TransactionType, type SecurityResponse } from '../../../api/generated/client';
import type { TransactionFilters } from '../api/useTransactions';
import { AccountSelect } from './AccountSelect';
import { SecurityPicker } from './SecurityPicker';

interface TransactionFilterBarProps {
  filters: TransactionFilters;
  onChange: (filters: TransactionFilters) => void;
}

export function TransactionFilterBar({ filters, onChange }: TransactionFilterBarProps) {
  const [security, setSecurity] = useState<SecurityResponse | null>(null);

  return (
    <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap' }}>
      <AccountSelect
        value={filters.accountId ?? ''}
        onChange={(event) => {
          onChange({ ...filters, accountId: event.target.value || undefined });
        }}
        sx={{ minWidth: 200 }}
      >
        <MenuItem value="">All accounts</MenuItem>
      </AccountSelect>
      <TextField
        select
        label="Type"
        value={filters.type ?? ''}
        onChange={(event) => {
          const type = TransactionType[event.target.value as keyof typeof TransactionType];
          onChange({ ...filters, type });
        }}
        sx={{ minWidth: 140 }}
      >
        <MenuItem value="">All types</MenuItem>
        {Object.values(TransactionType).map((type) => (
          <MenuItem key={type} value={type}>
            {type}
          </MenuItem>
        ))}
      </TextField>
      <SecurityPicker
        value={security}
        onChange={(selected) => {
          setSecurity(selected);
          onChange({ ...filters, securityId: selected?.id });
        }}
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
