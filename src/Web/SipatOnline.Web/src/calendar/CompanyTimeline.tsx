import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { CalendarCompanyDetail, CalendarTraining } from '@/api';
import { dayLabel } from '@/access/dates';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Button } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { dayToShow } from './calendarModel';
import { monthLabel } from './calendarWords';
import { daysOf, monthOf } from './months';
import { monthBarsOf, periodOf } from './periodModel';
import { saidOf } from './periodWords';
import { Waiting } from './SidePanel';
import { TimelineFrame, TimelineKey } from './TimelineFrame';
import { TimelineRow } from './TimelineRow';

/**
 * Which training a line is of, and the door to it: a long title goes to a second line, and the pointer over it says it
 * whole. That it is a draft is seen in the line, and said to who does not see it.
 */
function TrainingLead({ training }: { training: CalendarTraining }) {
  return (
    <span className="flex min-w-0 items-center gap-2">
      <Link className="relative line-clamp-2 min-w-0 text-sm leading-snug font-semibold text-balance text-foreground no-underline hover:underline" title={training.title} to={`/platform/companies/${training.companyId}/treinamentos/${training.id}`}>
        <span data-no-translate>{training.title}</span>
      </Link>
      {!training.isOut && <span className="sr-only">Rascunho</span>}
    </span>
  );
}

/**
 * The timeline of a company alone on the calendar: over the days, who it is and until when it is open, with the ways out;
 * under them, a line for each training it has in the month.
 */
export function CompanyTimeline({ month, today, detail, behind, down, onRetry, onLeave, onMonth }: {
  month: string; today: string;
  /** Null while the company has not come. */
  detail: CalendarCompanyDetail | null;
  /** Another company was chosen, and is on its way. */
  behind: boolean;
  down: string; onRetry: () => unknown;
  onLeave: () => void;
  onMonth: (month: string) => void;
}) {
  const days = daysOf(month).length;
  const trainings = (detail?.trainings ?? []).filter(training => monthBarsOf(periodOf(training), month).length > 0);
  const day = detail && dayToShow(detail.trainings, today);
  const elsewhere = day && monthOf(day) !== month ? monthOf(day) : null;

  function nothing() {
    if (!detail) return down ? <ErrorNote retry={onRetry}>{down}</ErrorNote> : <p className="m-0 text-sm text-muted-foreground"><Waiting>Carregando...</Waiting></p>;
    if (trainings.length > 0) return undefined;
    return (
      <>
        <p className="m-0 text-[0.9375rem] font-semibold text-foreground">{detail.trainings.length === 0 ? 'Nenhum treinamento desta empresa para mostrar.' : `Nada desta empresa em ${monthLabel(month)}.`}</p>
        {elsewhere && <Button onClick={() => onMonth(elsewhere)} size="sm" variant="outline">{`Ir para ${monthLabel(elsewhere)}`} <ArrowRight aria-hidden="true" /></Button>}
      </>
    );
  }

  const company = detail?.company;
  return (
    <TimelineFrame
      behind={behind}
      empty={nothing()}
      foot={trainings.length > 0 && <TimelineKey drafts={trainings.some(training => !training.isOut)} />}
      month={month}
      strip={
        <header className="flex shrink-0 flex-wrap items-center gap-x-4 gap-y-2 border-b border-edge px-(--pad) py-3 short:py-2">
          {company && <CompanyAvatar className="size-8" logo={company.logoReference} name={company.name} />}
          <div aria-live="polite" className="grid min-w-0 flex-1 gap-0.5">
            <h2 className="m-0 truncate text-base font-extrabold tracking-[-0.02em] text-forest focus:outline-none" tabIndex={-1}>{company ? <span data-no-translate>{company.name}</span> : 'Empresa'}</h2>
            {company && <p className="m-0 text-[0.8125rem] text-muted-foreground">{company.openUntil ? `Empresa aberta até ${dayLabel(company.openUntil)}` : 'Empresa sem prazo'}</p>}
          </div>
          <div className="flex flex-wrap gap-2">
            {company && <Button asChild size="sm" variant="outline"><Link to={`/platform/companies/${company.id}`}>Abrir empresa <ArrowRight aria-hidden="true" /></Link></Button>}
            <Button onClick={onLeave} size="sm" variant="ghost">Mostrar todas</Button>
          </div>
        </header>
      }
      subject={`${company?.id} ${month}`}
      today={today}
      year={null}
    >
      {trainings.map(training => (
        <TimelineRow
          days={days}
          draft={!training.isOut}
          key={training.id}
          lead={<TrainingLead training={training} />}
          month={month}
          period={periodOf(training)}
          said={saidOf(periodOf(training), month, [!training.isOut && 'rascunho'])}
        />
      ))}
    </TimelineFrame>
  );
}
