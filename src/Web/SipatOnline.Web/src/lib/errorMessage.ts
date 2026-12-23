/** What to say when something failed: the error's own words (the server's, or the network's), or a plain fallback. */
export function getErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : 'Não foi possível concluir a operação.';
}
