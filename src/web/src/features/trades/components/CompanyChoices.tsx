import Alert from '@mui/material/Alert';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import type { CompanyChoice, UnknownCompany } from '../../../api/generated/client';
import { CURRENCIES } from './currencies';
import { SecurityPicker, type SecurityOption } from './SecurityPicker';

/** The user's answer for one name in the file: a saved company, or else a new one. */
export interface CompanyAnswer {
  name: string;
  security: SecurityOption | null;
  newName: string;
  quoteCurrency: string;
}

export const toSuggestedAnswer = (company: UnknownCompany): CompanyAnswer => ({
  name: company.name,
  security: company.suggestion ?? null,
  newName: company.suggestedNewName,
  quoteCurrency: company.quoteCurrency,
});

export const toChoice = ({
  name,
  security,
  newName,
  quoteCurrency,
}: CompanyAnswer): CompanyChoice =>
  security ? { name, securityId: security.id } : { name, newName, quoteCurrency };

interface CompanyChoicesProps {
  answers: CompanyAnswer[];
  onChange: (answers: CompanyAnswer[]) => void;
}

/** Asks which company each new name is. Asked once: the answers are remembered. */
export function CompanyChoices({ answers, onChange }: CompanyChoicesProps) {
  const update = (name: string, change: Partial<CompanyAnswer>) => {
    onChange(answers.map((answer) => (answer.name === name ? { ...answer, ...change } : answer)));
  };

  return (
    <Stack spacing={2}>
      <Alert severity="info">
        Check these {answers.length} new names before saving. Pick a saved company, or leave it
        empty to add a new one. Names with the same new name become one company.
      </Alert>
      {answers.map((answer) => (
        <Stack
          key={answer.name}
          direction="row"
          useFlexGap
          spacing={2}
          sx={{ flexWrap: 'wrap', alignItems: 'center' }}
        >
          <Typography sx={{ width: 320 }}>{answer.name}</Typography>
          <SecurityPicker
            label="Saved company"
            value={answer.security}
            onChange={(security) => {
              update(answer.name, { security });
            }}
          />
          {!answer.security && (
            <>
              <TextField
                label="New company"
                required
                value={answer.newName}
                error={!answer.newName.trim()}
                onChange={(event) => {
                  update(answer.name, { newName: event.target.value });
                }}
                sx={{ minWidth: 320 }}
                slotProps={{ htmlInput: { maxLength: 200 } }}
              />
              <TextField
                select
                label="Currency"
                value={answer.quoteCurrency}
                onChange={(event) => {
                  update(answer.name, { quoteCurrency: event.target.value });
                }}
              >
                {CURRENCIES.map((currency) => (
                  <MenuItem key={currency} value={currency}>
                    {currency}
                  </MenuItem>
                ))}
              </TextField>
            </>
          )}
        </Stack>
      ))}
    </Stack>
  );
}
