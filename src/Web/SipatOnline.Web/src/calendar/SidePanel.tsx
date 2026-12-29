import type { ReactNode } from 'react';
import type { CalendarCompany } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';

/** What stands beside the calendar: the day chosen, the company chosen, or what a search found. */
export function SidePanel({ title, note, children }: { title: ReactNode; note?: ReactNode; children?: ReactNode }) {
  return (
    <section aria-live="polite" className="grid min-w-0 content-start gap-4 rounded-[1.25rem] border border-edge bg-card p-4 sm:p-5">
      <header className="grid gap-0.5">
        <h2 className="m-0 text-base font-extrabold tracking-[-0.02em] text-forest">{title}</h2>
        {note && <p className="m-0 text-[0.8125rem] text-muted-foreground">{note}</p>}
      </header>
      {children}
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
