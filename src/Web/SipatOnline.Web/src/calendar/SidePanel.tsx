import { Children, useLayoutEffect, useRef, type ReactNode } from 'react';
import type { CalendarCompany } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { cn } from '@/lib/utils';
import { whileBehind } from '@/ui/motion';

/** A wait said in the place of a note: it only shows when the wait is long enough to be one. */
export function Waiting({ children }: { children: ReactNode }) {
  return <span className="motion-safe:animate-loading-appear">{children}</span>;
}

/** The bar of a list that scrolls inside the panel: thin, and stronger under the pointer. */
const quietBar = '[scrollbar-width:thin] [scrollbar-color:--alpha(var(--color-forest)/22%)_transparent] hover:[scrollbar-color:--alpha(var(--color-forest)/42%)_transparent]';

/**
 * What stands beside the calendar: the day chosen, the company chosen, or what a search found. Beside the month it is as
 * tall as it (whoever holds it says how tall that is), with few names or with many, so going from a day to another moves
 * nothing but the names: its head and its foot stay, and what is between them scrolls. Under the month, on a phone, it is
 * as long as what it has.
 *
 * Only the head is read aloud when it changes: the day and how many companies, not every one of them. Its title can be
 * given the focus (by the page, when what was clicked went away with the panel before) and shows no line around it then:
 * it is where reading goes on from, not something to press.
 *
 * `behind`: what it shows is of before a change, and the new one is on its way. What it is given and has nothing in it
 * takes no room.
 */
export function SidePanel({ title, note, tools, foot, subject, behind = false, children }: {
  title: ReactNode; note?: ReactNode;
  /** What moves the panel, beside its title. */
  tools?: ReactNode;
  /** What is said of everything above it, or the ways out of the panel: it stays in sight while the rest scrolls. */
  foot?: ReactNode;
  /** What the names are of, a day or a search: when it changes they start from the top again, whatever was scrolled. */
  subject?: string | null;
  behind?: boolean; children?: ReactNode;
}) {
  const body = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => { if (body.current) body.current.scrollTop = 0; }, [subject]);
  return (
    <section className="flex min-h-0 min-w-0 flex-col overflow-hidden rounded-[1.25rem] border border-edge bg-card @min-[860px]:flex-1">
      <header className="flex shrink-0 items-start gap-2 p-4 sm:px-5 sm:pt-5">
        <div aria-live="polite" className="grid min-w-0 flex-1 gap-0.5">
          <h2 className="m-0 text-base font-extrabold tracking-[-0.02em] text-forest focus:outline-none" tabIndex={-1}>{title}</h2>
          {note && <p className="m-0 text-[0.8125rem] text-muted-foreground">{note}</p>}
        </div>
        {tools}
      </header>
      {Children.toArray(children).length > 0 && <div aria-busy={behind} ref={body} className={cn('grid min-h-0 flex-1 content-start gap-4 px-4 pb-4 sm:px-5 sm:pb-5 @min-[860px]:overflow-y-auto', quietBar, whileBehind(behind))}>{children}</div>}
      {foot && <footer className={cn('mt-auto shrink-0 border-t border-edge px-4 py-3 sm:px-5', whileBehind(behind))}>{foot}</footer>}
    </section>
  );
}

/** A company as a line of the panel: a click leaves it alone on the calendar. */
export function CompanyLine({ company, note, aside, onCompany }: { company: CalendarCompany; note?: ReactNode; aside?: ReactNode; onCompany: (id: string) => void }) {
  return (
    <li>
      <button
        className="m-0 flex w-full min-w-0 cursor-pointer items-center gap-3 rounded-lg border-0 bg-transparent px-2 py-1.5 text-left text-foreground transition-colors duration-150 hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring"
        onClick={() => onCompany(company.id)}
        type="button"
      >
        <CompanyAvatar className="size-8" logo={company.logoReference} name={company.name} />
        <span className="grid min-w-0 flex-1">
          <span className="truncate text-sm leading-snug font-semibold" data-no-translate>{company.name}</span>
          {note && <span className="truncate text-xs leading-snug text-muted-foreground">{note}</span>}
        </span>
        {aside && <span className="shrink-0 text-xs tabular-nums text-muted-foreground">{aside}</span>}
      </button>
    </li>
  );
}
