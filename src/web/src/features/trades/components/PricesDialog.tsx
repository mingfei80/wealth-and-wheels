import Alert from '@mui/material/Alert';
import Autocomplete from '@mui/material/Autocomplete';
import Box from '@mui/material/Box';
import ListItemText from '@mui/material/ListItemText';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import {
  PriceSource,
  type CurrentHoldingResponse,
  type PriceChoice,
  type TickerSuggestion,
} from '../../../api/generated/client';
import { FormDialog } from '../../../components/FormDialog';
import { formatPrice, joinTexts } from '../../../lib/format';
import { useSavePrices, useTickerSuggestions } from '../api/usePrices';
import { NumberField } from './NumberField';

const TICKER_SIZE = { flex: '2 1 260px' };

/** The parts of a company the dialog needs. */
export type PricedCompany = Pick<
  CurrentHoldingResponse,
  'securityId' | 'securityName' | 'quoteCurrency' | 'ticker' | 'price'
>;

interface PricesDialogProps {
  companies: PricedCompany[];
  onClose: () => void;
}

/** Asks where the prices of companies come from: a ticker, or a price that the user types in. */
export function PricesDialog({ companies: allCompanies, onClose }: PricesDialogProps) {
  // Only the ones with an unknown ticker are left after saving.
  const [companies, setCompanies] = useState(allCompanies);
  const [hasUnknown, setHasUnknown] = useState(false);
  const suggestions = useTickerSuggestions(companies.map((company) => company.securityId));
  const save = useSavePrices();
  const isLoading = suggestions.some((result) => result.isLoading);

  return (
    <FormDialog
      title={
        companies.length === 1 ? `Price of ${companies[0]?.securityName ?? ''}` : 'Find prices'
      }
      maxWidth="sm"
      error={save.error}
      isSaving={save.isPending || isLoading}
      onClose={onClose}
      onSubmit={(getValue) => {
        const prices = companies.flatMap<PriceChoice>(({ securityId, quoteCurrency }) => {
          const ticker = getValue(`ticker ${securityId}`).trim();
          const price = Number(getValue(`price ${securityId}`));
          // The ticker is filled in by the suggestion, so a typed-in price is the user's own choice.
          return price > 0
            ? [{ securityId, price, currency: quoteCurrency }]
            : ticker
              ? [{ securityId, ticker }]
              : [];
        });
        if (prices.length === 0) {
          onClose();
          return;
        }

        save.mutate(prices, {
          onSuccess: (unknownIds) => {
            if (unknownIds.length === 0) {
              onClose();
            } else {
              setHasUnknown(true);
              setCompanies(companies.filter(({ securityId }) => unknownIds.includes(securityId)));
            }
          },
        });
      }}
    >
      <Typography>
        Check the suggested tickers: a company can have several, in different currencies. A price
        that you type in is used instead of the ticker, and stays the same until you change it.
      </Typography>
      <Typography color="textSecondary">
        Names, ISINs and tickers are looked up at Yahoo Finance. Your shares and amounts are never
        sent.
      </Typography>
      {suggestions.some((result) => result.isError) && (
        <Alert severity="warning">
          Some tickers can’t be searched now. You can type them in yourself, or try again later.
        </Alert>
      )}
      {hasUnknown && (
        <Alert severity="warning">
          Not saved, because Yahoo Finance doesn’t know these tickers. Any other prices are saved.
        </Alert>
      )}
      {companies.map((company, index) => (
        <CompanyPriceFields
          key={company.securityId}
          company={company}
          // Until the search is done the field can't have its first value.
          suggestions={suggestions[index]?.isLoading ? undefined : (suggestions[index]?.data ?? [])}
        />
      ))}
    </FormDialog>
  );
}

interface CompanyPriceFieldsProps {
  company: PricedCompany;
  /** Undefined during the search. */
  suggestions: TickerSuggestion[] | undefined;
}

function CompanyPriceFields({ company, suggestions }: CompanyPriceFieldsProps) {
  const { securityId, securityName, quoteCurrency, ticker, price } = company;
  // An imported ticker without a price is probably another company's at the price provider.
  const savedTicker = price?.source === PriceSource.Live ? ticker : undefined;

  return (
    <Box
      component="fieldset"
      sx={{ border: 0, m: 0, p: 0, display: 'flex', flexWrap: 'wrap', gap: 1 }}
    >
      <Typography component="legend" sx={{ mb: 1, p: 0 }}>
        {securityName}
      </Typography>
      {suggestions ? (
        <TickerField
          name={`ticker ${securityId}`}
          suggestions={suggestions}
          firstTicker={savedTicker ?? suggestions.find((item) => item.isLikely)?.ticker}
        />
      ) : (
        <TextField disabled label="Searching…" sx={TICKER_SIZE} />
      )}
      <NumberField
        name={`price ${securityId}`}
        label={`Or a price (${quoteCurrency})`}
        defaultValue={price?.source === PriceSource.TypedIn ? price.price : ''}
        fullWidth={false}
        sx={{ flex: '1 1 160px' }}
      />
    </Box>
  );
}

interface TickerFieldProps {
  name: string;
  suggestions: TickerSuggestion[];
  firstTicker: string | undefined;
}

/** A ticker from the list or typed in, with the name and price it belongs to, so the user can check it. */
function TickerField({ name, suggestions, firstTicker = '' }: TickerFieldProps) {
  const [ticker, setTicker] = useState(firstTicker);
  const describe = (value: string) => {
    const found = suggestions.find((item) => item.ticker === value);
    return found && joinTexts(found.name, found.exchange, formatPrice(found.price, found.currency));
  };

  return (
    <Autocomplete
      freeSolo
      options={suggestions.map((item) => item.ticker)}
      defaultValue={firstTicker}
      // The search already chose what fits.
      filterOptions={(options) => options}
      onInputChange={(_event, value) => {
        setTicker(value);
      }}
      renderOption={({ key, ...props }, option) => (
        <li key={key} {...props}>
          <ListItemText primary={option} secondary={describe(option)} />
        </li>
      )}
      sx={TICKER_SIZE}
      renderInput={(params) => (
        <TextField {...params} name={name} label="Ticker" helperText={describe(ticker)} />
      )}
    />
  );
}
