import Chip from '@mui/material/Chip';

/**
 * Which data the app is using, so real data isn't typed into the wrong one. Only development runs through the Vite dev
 * server, and it only uses the development database. Live always has the built web app (docs/live.md).
 */
export function DatabaseLabel() {
  const isDevelopment = import.meta.env.DEV;

  return (
    <Chip
      label={isDevelopment ? 'Development' : 'Live'}
      color={isDevelopment ? 'warning' : 'success'}
      size="small"
      sx={{ ml: 2, mr: 1, flexShrink: 0 }}
    />
  );
}
