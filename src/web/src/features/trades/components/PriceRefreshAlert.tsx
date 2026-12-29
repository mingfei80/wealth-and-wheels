import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import { useRefreshPrices } from '../api/usePrices';

/** Gets new prices while the page is open, and only shows something when that fails. */
export function PriceRefreshAlert() {
  const { isError, isFetching, refetch } = useRefreshPrices();

  return (
    isError && (
      <Alert
        severity="warning"
        action={
          <Button color="inherit" size="small" loading={isFetching} onClick={() => void refetch()}>
            Try again
          </Button>
        }
      >
        New prices can’t be loaded, so you see the last known ones.
      </Alert>
    )
  );
}
