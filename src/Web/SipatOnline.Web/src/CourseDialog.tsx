import { useContext, useEffect, useId, useRef, type ReactNode } from 'react';
import { createPortal } from 'react-dom';

import { BrandThemeContext } from './branding';
import { keepTabInside, useIsolatedLayer } from './lib/isolatedLayer';
import { cn } from './lib/utils';

const panelClasses = 'w-[min(100%,28rem)] max-h-[calc(100dvh-2.5rem)] overflow-auto overscroll-contain rounded-[1rem] border border-solid border-border bg-card p-[1.375rem] text-foreground shadow-[0_1.25rem_4rem_--alpha(var(--color-scrim)/20%)] motion-safe:origin-[50%_70%] motion-safe:animate-dialog-arrive max-[681px]:max-h-[calc(100dvh-1.5rem)] max-[681px]:p-[1rem]';
// the participant's dialog, over the trainings
const learnerPanel = "w-[min(100%,56rem)] rounded-[1.25rem] border-edge bg-white p-[clamp(1.25rem,3vw,2rem)] text-forest [font-family:'Plus_Jakarta_Sans',Inter,Arial,sans-serif] max-[681px]:p-[clamp(1.25rem,3vw,2rem)] max-[601px]:p-[1.1rem]";
const closeClasses = 'grid size-[2rem] shrink-0 cursor-pointer place-items-center rounded-[0.375rem] border-0 bg-transparent p-0 text-[1.5rem] leading-none text-muted-foreground hover:bg-muted hover:text-foreground motion-safe:transition-[background-color,border-color,color,box-shadow,transform] motion-safe:[transition-duration:140ms] motion-safe:[transition-timing-function:ease,ease,ease,ease,cubic-bezier(0.16,1,0.3,1)]';

export default function CourseDialog({ title, onClose, children, wide = false, busy = false, learner = false }: {
  title: string; onClose: () => void; children: ReactNode; wide?: boolean; busy?: boolean; learner?: boolean;
}) {
  const panel = useRef<HTMLDivElement>(null);
  const titleId = useId();
  const theme = useContext(BrandThemeContext);
  useIsolatedLayer(panel, { focus: ['[data-autofocus]', 'input:not([type=file]), textarea, button'] });
  useEffect(() => { if (busy) panel.current?.focus(); }, [busy]);
  return createPortal(<div
    className="fixed inset-0 z-[1000] flex items-center justify-center bg-scrim/45 p-[1.25rem] motion-safe:animate-dialog-backdrop max-[681px]:p-[0.75rem]" style={theme} onClick={event => {
    if (event.target === event.currentTarget && !busy) onClose();
  }}>
    <div aria-labelledby={titleId} aria-modal="true" className={cn(panelClasses, wide && 'w-[min(100%,66rem)]', learner && learnerPanel)}
      onKeyDown={event => {
        if (event.key === 'Escape') { event.stopPropagation(); if (!busy) onClose(); }
        keepTabInside(event, panel.current);
      }} ref={panel} role="dialog" tabIndex={-1}>
      <div className={cn('mb-[1.125rem] flex items-center justify-between gap-[0.75rem]', learner && 'mb-[0.5rem] items-start')}>
        <h2 className={cn('m-0 text-[1.1rem]', learner && 'pt-[0.2rem] text-[1.2rem] tracking-[-0.02em]')} id={titleId}>{title}</h2>
        <button aria-label={`Fechar ${title.toLowerCase()}`} className={cn(closeClasses, learner && 'rounded-full bg-paper text-ink-soft hover:bg-action-soft hover:text-forest')} disabled={busy}
          onClick={onClose} type="button">×</button>
      </div>
      {children}
    </div>
  </div>, document.body);
}
