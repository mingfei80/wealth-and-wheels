import Autocomplete from '@mui/material/Autocomplete';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import type { SecurityResponse } from '../../../api/generated/client';
import { useSecurities } from '../api/useSecurities';

/** The parts of a company the picker needs. */
export type SecurityOption = Pick<SecurityResponse, 'id' | 'name'>;

interface SecurityPickerProps {
  value: SecurityOption | null;
  onChange: (security: SecurityOption | null) => void;
  isRequired?: boolean;
  label?: string;
}

/** Finds a company or fund as the user types. The API does the searching. */
export function SecurityPicker({
  value,
  onChange,
  isRequired = false,
  label = 'Company',
}: SecurityPickerProps) {
  const [search, setSearch] = useState('');
  const { data: securities = [], isFetching } = useSecurities(search);

  return (
    <Autocomplete<SecurityOption>
      value={value}
      onChange={(_event, security) => {
        onChange(security);
      }}
      onInputChange={(_event, text) => {
        setSearch(text);
      }}
      options={securities}
      filterOptions={(options) => options}
      getOptionLabel={(security) => security.name}
      getOptionKey={(security) => security.id}
      isOptionEqualToValue={(option, selected) => option.id === selected.id}
      loading={isFetching}
      noOptionsText="No companies found"
      sx={{ minWidth: 220 }}
      renderInput={(params) => <TextField {...params} label={label} required={isRequired} />}
    />
  );
}
