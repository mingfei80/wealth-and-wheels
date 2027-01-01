import MenuItem from '@mui/material/MenuItem';
import TextField from '@mui/material/TextField';

interface YearSelectProps {
  year: number;
  firstYear: number;
  lastYear: number;
  onChange: (year: number) => void;
}

/** A list of the years with payments, the newest first. */
export function YearSelect({ year, firstYear, lastYear, onChange }: YearSelectProps) {
  const years = Array.from({ length: lastYear - firstYear + 1 }, (_, index) => lastYear - index);

  return (
    <TextField
      select
      size="small"
      label="Year"
      value={year}
      onChange={(event) => {
        onChange(Number(event.target.value));
      }}
      sx={{ minWidth: 90 }}
    >
      {years.map((option) => (
        <MenuItem key={option} value={option}>
          {option}
        </MenuItem>
      ))}
    </TextField>
  );
}
