import { ApiException } from './generated/client';

/** True when the API answered 401: signed out, or wrong sign-in details. */
export function isUnauthorized(error: unknown): boolean {
  return error instanceof ApiException && error.status === 401;
}
