import { ApiException, type HttpValidationProblemDetails } from './generated/client';

/** The API's own messages when it rejected the input, otherwise a general one. */
export function getErrorMessage(error: unknown): string {
  if (ApiException.isApiException(error) && error.status === 400) {
    const problem = error.result as HttpValidationProblemDetails | null;
    const messages = Object.values(problem?.errors ?? {}).flat();
    if (messages.length > 0) {
      return messages.join(' ');
    }
  }
  return 'Something went wrong. Please try again.';
}
