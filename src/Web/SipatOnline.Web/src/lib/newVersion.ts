/** Long enough that a page which still fails right after the reload is not reloaded in a loop. */
const RELOAD_AGAIN_AFTER_MS = 60_000;

/**
 * A page that loads on demand is a file of the version the browser opened. After a new version goes up that file is
 * gone: the page is loaded again to pick the new version up, instead of failing where it stands. The reload is
 * remembered with its time, not for good: a failure later in the same tab (a weak network, another deploy that day)
 * reloads again instead of leaving the page blank.
 */
export function reloadForNewVersion(error: unknown): never | Promise<never> {
  const key = 'sipat:reloaded-for-version';
  let recent = true;
  try {
    const last = Number(sessionStorage.getItem(key));
    recent = Number.isFinite(last) && last > 0 && Date.now() - last < RELOAD_AGAIN_AFTER_MS;
    if (!recent) sessionStorage.setItem(key, String(Date.now()));
  } catch { /* no storage: do not risk a loop */ }
  if (recent) throw error;
  window.location.reload();
  return new Promise<never>(() => undefined);
}
