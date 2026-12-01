/**
 * A page that loads on demand is a file of the version the browser opened. After a new version goes up that file is
 * gone: the page is loaded again, once, to pick the new version up, instead of failing where it stands.
 */
export function reloadForNewVersion(error: unknown): never | Promise<never> {
  const key = 'sipat:reloaded-for-version';
  let already = true;
  try { already = sessionStorage.getItem(key) === '1'; if (!already) sessionStorage.setItem(key, '1'); } catch { /* no storage: do not risk a loop */ }
  if (already) throw error;
  window.location.reload();
  return new Promise<never>(() => undefined);
}
