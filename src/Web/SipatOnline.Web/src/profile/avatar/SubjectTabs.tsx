import { motion } from 'motion/react';
import { useEffect, useId, useRef, useState } from 'react';
import { cn } from '@/lib/utils';
import { chooseWithArrows } from './arrows';
import { subjects, type Subject } from './subjects';

/** The subjects, side by side: on a phone in one row that slides, faded on the side where there are more; on a computer in as many as it takes. */
export function SubjectTabs({ open, onOpen }: { open: Subject; onOpen: (subject: Subject) => void }) {
  const id = useId();
  const row = useRef<HTMLDivElement>(null);
  const [more, setMore] = useState({ before: false, after: false });
  const look = () => {
    const box = row.current;
    if (!box) return;
    const before = box.scrollLeft > 4, after = box.scrollLeft + box.clientWidth < box.scrollWidth - 4;
    setMore(known => (known.before === before && known.after === after ? known : { before, after }));
  };
  // the one that is open stays in sight on the row
  useEffect(() => {
    const box = row.current, tab = box?.querySelector<HTMLElement>('[aria-selected="true"]');
    if (box && tab && box.scrollWidth > box.clientWidth) box.scrollTo({ left: tab.offsetLeft - (box.clientWidth - tab.offsetWidth) / 2, behavior: 'smooth' });
  }, [open]);
  useEffect(() => {
    look();
    window.addEventListener('resize', look);
    return () => window.removeEventListener('resize', look);
  }, []);

  return <div className="overflow-hidden rounded-[1.375rem] bg-white/10 ring-1 ring-white/8 ring-inset max-lg:rounded-full">
    <div aria-label="O que mudar" onKeyDown={chooseWithArrows} onScroll={look} ref={row} role="tablist"
      className={cn('relative flex gap-1 p-1 max-lg:overflow-x-auto max-lg:[scrollbar-width:none] lg:flex-wrap',
        more.before && more.after ? '[mask-image:linear-gradient(90deg,transparent,#000_3rem,#000_calc(100%-3rem),transparent)]'
          : more.after ? '[mask-image:linear-gradient(90deg,#000_calc(100%-3.5rem),transparent)]' : more.before && '[mask-image:linear-gradient(90deg,transparent,#000_3.5rem)]')}>
      {subjects.map(subject => {
        const active = subject.id === open.id;
        return <button aria-controls="avatar-choices" aria-selected={active} key={subject.id} onClick={() => onOpen(subject)} role="tab" tabIndex={active ? 0 : -1} type="button"
          className={cn('relative isolate m-0 inline-flex min-h-10 shrink-0 cursor-pointer items-center justify-center rounded-full border-0 bg-transparent px-3.5 font-display text-[0.9375rem] transition-colors duration-200 max-lg:px-4',
            'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--rank-tint)', active ? 'font-bold text-(--rank-ink)' : 'font-medium text-white/80 hover:text-white')}>
          {active && <motion.span className="absolute inset-0 -z-10 rounded-full bg-white shadow-[0_6px_16px_-8px_rgb(0_0_0/60%)]" layoutId={`${id}-open`} transition={{ type: 'spring', stiffness: 480, damping: 38 }} />}
          {subject.label}
        </button>;
      })}
    </div>
  </div>;
}
