import { offlineMessage } from '@/api/apiError';

/** What the chat and the comments say when something failed: without an answer of the server, that there is no connection. */
export const sayError = (error: unknown): string => (error instanceof TypeError ? offlineMessage
  : getErrorMessage(error, 'Não foi possível concluir. Tente de novo.'));

/** What to say when something failed: the error's own words (the server's, or the network's), or a plain fallback. */
export function getErrorMessage(error: unknown, fallback = 'Não foi possível concluir a operação.'): string {
  return error instanceof Error ? error.message : fallback;
}
