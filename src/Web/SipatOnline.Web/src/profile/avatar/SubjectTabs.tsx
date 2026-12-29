import { cn } from '@/lib/utils';
import { chooseWithArrows } from './arrows';
import { SubjectIcon } from './SubjectIcon';
import { subjects, type Subject } from './subjects';

/** What can be changed, all of it in sight: a drawing and a word for each. */
export function SubjectTabs({ open, onOpen, className }: { open: Subject; onOpen: (subject: Subject) => void; className?: string }) {
  return <div aria-label="O que mudar" className={cn('grid grid-cols-6 gap-1 sm:gap-2', className)} onKeyDown={chooseWithArrows} role="tablist">
    {subjects.map(subject => {
      const active = subject.id === open.id;
      return <button aria-controls="avatar-choices" aria-selected={active} key={subject.id} onClick={() => onOpen(subject)} role="tab" tabIndex={active ? 0 : -1} type="button"
        className={cn('group m-0 grid min-w-0 cursor-pointer justify-items-center gap-1 rounded-2xl border-0 bg-transparent px-0 py-1 font-display text-[0.875rem] leading-tight sm:text-[0.9375rem]',
          'focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-(--rank-tint)', active ? 'font-bold text-white' : 'font-medium text-white/80 hover:text-white')}>
        <span className={cn('grid size-12 place-items-center rounded-full transition-[background-color,color,transform] duration-200 sm:size-14',
          active ? 'scale-105 bg-white text-(--rank-ink) shadow-[0_8px_20px_-10px_rgb(0_0_0/80%)]' : 'bg-white/12 text-white ring-1 ring-white/14 ring-inset group-hover:bg-white/22')}>
          <SubjectIcon className="size-8 sm:size-9" id={subject.id} />
        </span>
        {subject.label}
      </button>;
    })}
  </div>;
}
