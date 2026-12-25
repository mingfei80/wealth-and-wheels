import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Checkbox from '@mui/material/Checkbox';
import Container from '@mui/material/Container';
import FormControlLabel from '@mui/material/FormControlLabel';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import { Navigate, useLocation } from 'react-router';
import { isUnauthorized } from '../../../api/isUnauthorized';
import { LoadingScreen } from '../../../components/LoadingScreen';
import { useCurrentUser } from '../api/useCurrentUser';
import { useLogin } from '../api/useLogin';

export function LoginPage() {
  const { data: user, isPending } = useCurrentUser();
  const login = useLogin();
  const location = useLocation();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [shouldRemember, setShouldRemember] = useState(false);

  if (isPending) {
    return <LoadingScreen />;
  }

  if (user) {
    // Back to the page that sent the user here.
    const state = location.state as { from?: string } | null;
    return <Navigate to={state?.from ?? '/'} replace />;
  }

  return (
    <Container component="main" maxWidth="xs" sx={{ py: 8 }}>
      <Stack
        component="form"
        spacing={2}
        onSubmit={(event) => {
          event.preventDefault();
          login.mutate({ email, password, rememberMe: shouldRemember });
        }}
      >
        <Typography variant="h4" component="h1">
          Sign in
        </Typography>
        {login.isError && (
          <Alert severity="error">
            {isUnauthorized(login.error)
              ? 'Email or password is incorrect, or the account is temporarily locked.'
              : 'Something went wrong. Please try again.'}
          </Alert>
        )}
        <TextField
          label="Email"
          type="email"
          autoComplete="username"
          required
          autoFocus
          value={email}
          onChange={(event) => {
            setEmail(event.target.value);
          }}
        />
        <TextField
          label="Password"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(event) => {
            setPassword(event.target.value);
          }}
        />
        <FormControlLabel
          label="Keep me signed in on this device"
          control={
            <Checkbox
              checked={shouldRemember}
              onChange={(event) => {
                setShouldRemember(event.target.checked);
              }}
            />
          }
        />
        <Button type="submit" variant="contained" size="large" loading={login.isPending}>
          Sign in
        </Button>
      </Stack>
    </Container>
  );
}
