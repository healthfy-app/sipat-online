import LoadingState from '../LoadingState';
import { cn } from '../lib/utils';

/** The page's own sign (index.html), the same as this one, was already in sight when the app came to take its place. */
const inSight = (() => {
  const sign = document.querySelector('[data-first-wait]');
  return !!sign && getComputedStyle(sign).opacity !== '0';
})();

/** What stands on the screen until there is a portal to show; the sign itself only comes when the wait is real. */
export function PortalLoading() {
  return <div className="grid min-h-screen place-items-center p-6 text-muted-foreground">
    <LoadingState className={cn('min-h-48 flex-col text-center', !inSight && 'motion-safe:animate-loading-appear')}>Carregando o portal...</LoadingState>
  </div>;
}
