import { ArrowRight } from 'lucide-react';
import type { CalendarCompany, CalendarPeriods, CalendarYear } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Button } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { Pagination } from '@/components/ui/pagination';
import { monthLabel } from './calendarWords';
import { daysOf, monthOf } from './months';
import { saidOf } from './periodWords';
import { Waiting } from './SidePanel';
import { TimelineFrame, TimelineKey } from './TimelineFrame';
import { TimelineRow } from './TimelineRow';

/** The nearest month of the year with somebody in training, the ones ahead first; null when the year has no other. */
function busyMonthNear(year: CalendarYear | null, month: string): string | null {
  if (year?.year !== Number(month.slice(0, 4))) return null;
  const at = Number(month.slice(5, 7)) - 1;
  const busy = year.months.flatMap((companies, index) => (companies > 0 && index !== at ? [index] : []));
  const near = busy.find(index => index > at) ?? busy.at(-1);
  return near === undefined ? null : `${year.year}-${String(near + 1).padStart(2, '0')}`;
}

/**
 * Who a line is of: a click anywhere on the line leaves the company alone on the calendar. A name that does not fit is
 * said whole to the pointer over it. That it is a draft is seen in the line, and said to who does not see it.
 */
function CompanyLead({ company, draft, onCompany }: { company: CalendarCompany; draft: boolean; onCompany: (id: string) => void }) {
  return (
    <button
      className="m-0 flex min-h-0 w-full min-w-0 cursor-pointer items-center gap-2.5 border-0 bg-transparent p-0 text-left text-foreground after:absolute after:inset-0 focus-visible:outline-none focus-visible:after:outline-2 focus-visible:after:-outline-offset-2 focus-visible:after:outline-ring"
      onClick={() => onCompany(company.id)}
      type="button"
    >
      <CompanyAvatar className="size-6 rounded-[0.375rem] p-0.5 text-[0.625rem]" logo={company.logoReference} name={company.name} />
      <span className="relative z-1 truncate text-sm leading-snug font-semibold" data-no-translate title={company.name}>{company.name}</span>
      {draft && <span className="sr-only">Rascunho</span>}
    </button>
  );
}

/** How many lines there are, which of them these are, and the way to the others. */
interface TimelinePaging { page: number; size: number; onPage: (page: number) => void; onSize: (size: number) => void }

/**
 * The timeline of every company of a month: one line each, from the day it comes to the calendar to the day it leaves it,
 * who has training in the month first. It is read the same with five companies and with a thousand, which come a page at
 * a time; a name written in the search leaves only the companies it finds in the month.
 */
export function CompaniesTimeline({ month, today, year, periods, behind, down, onRetry, search, paging, onCompany, onDay, onMonth }: {
  /** The month asked for. */
  month: string; today: string;
  /** The last year that came; null while none has. */
  year: CalendarYear | null;
  /** The page of lines on the screen, which may be of before a change (`behind`); null while none has come. */
  periods: CalendarPeriods | null;
  behind: boolean; down: string; onRetry: () => unknown;
  search: string; paging: TimelinePaging;
  onCompany: (id: string) => void; onDay: (day: string) => void; onMonth: (month: string) => void;
}) {
  // the lines of before stay under their own days until the ones of the month asked for come
  const shown = periods ? monthOf(periods.from) : month;
  const days = daysOf(shown).length;
  const near = search ? null : busyMonthNear(year, month);

  function nothing() {
    if (!periods) return down ? null : <p className="m-0 text-sm text-muted-foreground"><Waiting>Carregando...</Waiting></p>;
    if (periods.total > 0) return undefined;
    return (
      <>
        <p className="m-0 text-[0.9375rem] font-semibold text-foreground first-letter:uppercase">{search ? `Nenhuma empresa com esse nome em ${monthLabel(shown)}.` : `Nenhuma empresa em ${monthLabel(shown)}.`}</p>
        {search && <p className="m-0 max-w-md text-sm text-muted-foreground">Aperte Enter para procurar nos outros meses.</p>}
        {near && <Button onClick={() => onMonth(near)} size="sm" variant="outline">{`Ir para ${monthLabel(near)}`} <ArrowRight aria-hidden="true" /></Button>}
      </>
    );
  }

  return (
    <>
      <ErrorNote retry={onRetry}>{down}</ErrorNote>
      <TimelineFrame
        behind={behind}
        // the count is of every company: over the ones a search left, it would say another thing
        counting={!search}
        onDay={onDay}
        empty={nothing()}
        foot={periods && periods.total > 0 && <>
          <TimelineKey drafts={periods.companies.some(line => !line.isOut)} />
          <Pagination busy={behind} className="ml-auto" label="Paginação das empresas" onPage={paging.onPage} onSize={paging.onSize} page={paging.page} size={paging.size} total={periods.total} />
        </>}
        month={shown}
        subject={`${shown} ${periods?.offset ?? 0} ${search}`}
        today={today}
        year={year}
      >
        {periods?.companies.map(line => (
          <TimelineRow
            days={days}
            draft={!line.isOut}
            key={line.company.id}
            lead={<CompanyLead company={line.company} draft={!line.isOut} onCompany={onCompany} />}
            month={shown}
            period={line}
            said={saidOf(line, shown, [line.trainings > 1 && `${line.trainings} treinamentos`, !line.isOut && 'rascunho', line.company.isDemo && 'demonstração'])}
          />
        ))}
      </TimelineFrame>
    </>
  );
}
