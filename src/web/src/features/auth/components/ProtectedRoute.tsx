import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import { Navigate, Outlet, useLocation } from 'react-router';
import { LoadingScreen } from '../../../components/LoadingScreen';
import { useCurrentUser } from '../api/useCurrentUser';

/** Shows its child pages only to a signed-in user. The API enforces access; this only decides what to show. */
export function ProtectedRoute() {
  const { data: user, isPending, refetch } = useCurrentUser();
  const location = useLocation();

  if (isPending) {
    return <LoadingScreen />;
  }

  if (user === undefined) {
    return (
      <Alert severity="error" action={<Button onClick={() => void refetch()}>Try again</Button>}>
        The server can’t be reached.
      </Alert>
    );
  }

  if (user === null) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  return <Outlet />;
}
