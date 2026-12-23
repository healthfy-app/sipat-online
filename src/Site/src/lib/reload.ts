/**
 * A deploy replaces the site's files, and a page left open asks for pieces that are no longer there. Loading the site
 * again brings the new ones; it is done once, and a second failure right after it is shown to the visitor instead. Only
 * a page's piece does this: what is asked for in the middle of one, such as the PDF, fails there and loses nothing typed.
 */
const name = 'sipat-recarga';
/** A failure this soon after a reload is not cured by another. */
export const reloadPause = 60_000;

export const mayReload = (last: string | null, now: number) => now - (Number(last) || 0) >= reloadPause;

/** Whether the site was sent to load again. */
function reload() {
  try {
    if (!mayReload(sessionStorage.getItem(name), Date.now())) return false;
    sessionStorage.setItem(name, String(Date.now()));
  } catch {
    return false; // with nowhere to note the reload, it could go round for ever
  }
  window.location.reload();
  return true;
}

/** For the piece of a page: while the site loads again it stays unanswered, so no error shows in between. */
export const reloadIfMissing = <T>(piece: () => Promise<T>) => () =>
  piece().catch((problem: unknown) => {
    if (!reload()) throw problem; // the error boundary takes over
    return new Promise<T>(() => undefined);
  });
