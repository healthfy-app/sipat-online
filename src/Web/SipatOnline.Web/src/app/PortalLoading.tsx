import LoadingState from '@/components/LoadingState';
import { cn } from '../lib/utils';

/** The page's own sign (index.html), the same as this one, was already in sight when the app came to take its place. */
const inSight = (() => {
  const sign = document.querySelector('[data-first-wait]');
  return !!sign && getComputedStyle(sign).opacity !== '0';
})();

/**
 * What stands on the screen until there is a portal to show; the sign itself only comes when the wait is real. It is
 * written in the device's own letters: a font for these words would take the line from the code everyone is waiting for.
 */
export function PortalLoading() {
  return <div className="grid min-h-screen place-items-center p-6 font-[system-ui,sans-serif] text-muted-foreground">
    <LoadingState className={cn('min-h-48 flex-col text-center', !inSight && 'motion-safe:animate-loading-appear')}>Carregando o portal...</LoadingState>
  </div>;
}
