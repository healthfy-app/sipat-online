/**
 * A deploy replaces the site's files, and a page left open asks for pieces that are no longer there. Loading the site
 * again brings the new ones; it is done once, and a second failure right after it is shown to the visitor instead.
 */
const name = 'sipat-recarga';
/** A failure this soon after a reload is not cured by another. */
export const reloadPause = 60_000;

export const mayReload = (last: string | null, now: number) => now - (Number(last) || 0) >= reloadPause;

export function reloadOnMissingPiece() {
  window.addEventListener('vite:preloadError', event => {
    try {
      if (!mayReload(sessionStorage.getItem(name), Date.now())) return;
      sessionStorage.setItem(name, String(Date.now()));
    } catch {
      return; // with nowhere to note the reload, it could go round for ever: the error boundary takes over
    }
    event.preventDefault();
    window.location.reload();
  });
}
