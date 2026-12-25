import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Snackbar from '@mui/material/Snackbar';
import Typography from '@mui/material/Typography';
import { useCurrentUser } from '../features/auth/api/useCurrentUser';
import { useLogout } from '../features/auth/api/useLogout';

/** Who is signed in, and the sign-out button. */
export function UserMenu() {
  const { data: user } = useCurrentUser();
  const logout = useLogout();

  return (
    <>
      <Typography noWrap sx={{ ml: 'auto', mr: 1 }}>
        {user?.displayName}
      </Typography>
      <Button
        color="inherit"
        loading={logout.isPending}
        onClick={() => {
          logout.mutate();
        }}
        sx={{ flexShrink: 0 }}
      >
        Sign out
      </Button>
      <Snackbar open={logout.isError}>
        <Alert severity="error">You are still signed in. Please try again.</Alert>
      </Snackbar>
    </>
  );
}
