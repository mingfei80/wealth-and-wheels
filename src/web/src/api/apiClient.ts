import { AuthClient } from './generated/client';

// Same origin in every environment, so no base URL is needed and the auth cookie is sent automatically.
export const authClient = new AuthClient();
