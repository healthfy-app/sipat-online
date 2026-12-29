import { useContext, useEffect, useRef, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { BrandThemeContext } from '@/branding';
import { keepTabInside, useIsolatedLayer } from '@/lib/isolatedLayer';

/**
 * Full-screen stage for a game: the page (and the paused video) stays visible, dimmed and
 * blurred, behind the game. Traps focus, makes the page inert and closes with Escape.
 * The panel keeps one height from the opening to the result (the whole screen on a phone), so
 * nothing changes place between one moment of the game and the next; what does not fit is scrolled.
 */
export default function GameStage({ label, onClose, busy = false, sample = false, children }: {
  label: string; onClose: () => void; busy?: boolean; /** One of the games made up for a demonstration. */ sample?: boolean; children: ReactNode;
}) {
  const panel = useRef<HTMLDivElement>(null);
  const theme = useContext(BrandThemeContext);
  // Escape closes the game wherever the focus is: a button that went away ("Jogar de novo") leaves it on the page
  const escape = useRef({ busy, onClose });
  escape.current = { busy, onClose };
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      if (event.key !== 'Escape' || event.defaultPrevented || panel.current?.contains(event.target as Node)) return;
      event.stopPropagation();
      panel.current?.focus();
      if (!escape.current.busy) escape.current.onClose();
    };
    document.addEventListener('keydown', onKey, true);
    return () => document.removeEventListener('keydown', onKey, true);
  }, []);
  useIsolatedLayer(panel, { focus: ['[autofocus], button'], keepInnerFocus: true });

  return createPortal(<div className="fixed inset-0 z-[1000] flex overflow-y-auto bg-moss-815/68 p-2 [-webkit-backdrop-filter:blur(10px)_saturate(.9)] [backdrop-filter:blur(10px)_saturate(.9)] motion-safe:animate-stage-in sm:p-6" data-sample={sample || undefined} style={theme}>
    <div aria-label={label} aria-modal="true" className="relative m-auto flex min-h-[calc(100dvh-1rem)] w-full max-w-3xl flex-col outline-none motion-safe:animate-stage-panel-in sm:min-h-[min(40rem,calc(100dvh-3rem))]" data-no-translate="hints"
      onKeyDown={event => {
        if (event.key === 'Escape') { event.stopPropagation(); if (!busy) onClose(); }
        keepTabInside(event, panel.current);
      }} ref={panel} role="dialog" tabIndex={-1}>
      {children}
    </div>
  </div>, document.body);
}
