import LoadingState from '../LoadingState';

/** The page's own sign (index.html), the same as this one, was already in sight when the app came to take its place. */
const inSight = (() => {
  const sign = document.querySelector('[data-first-wait]');
  return !!sign && getComputedStyle(sign).opacity !== '0';
})();

/** What stands on the screen until there is a portal to show; the sign itself only comes when the wait is real (Motion.css). */
export function PortalLoading() {
  // in the device's own letters, so that nobody downloads a font for these words
  return <div className="app-loading font-[system-ui,sans-serif]">
    <LoadingState className={inSight ? 'animate-none!' : ''}>Carregando o portal...</LoadingState>
  </div>;
}
