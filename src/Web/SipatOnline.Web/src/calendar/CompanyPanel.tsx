import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { CalendarCompanyDetail, CalendarTraining } from '@/api';
import { dayLabel } from '@/access/dates';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { periodLabel } from './calendarWords';
import { SidePanel, Waiting } from './SidePanel';

/** One training of the company: its days, until when it can be taken, and the door to it. */
function TrainingLine({ training, onDay }: { training: CalendarTraining; onDay: (day: string) => void }) {
  const [first] = training.heldOn;
  const last = training.heldOn.at(-1) ?? first;
  return (
    <li className="grid gap-1 border-t border-edge py-3 first:border-t-0 first:pt-0 last:pb-0">
      <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
        <Link className="min-w-0 text-sm leading-snug font-semibold text-foreground no-underline hover:underline" to={`/platform/companies/${training.companyId}/treinamentos/${training.id}`}>
          <span data-no-translate>{training.title}</span>
        </Link>
        {!training.isOut && <Badge variant="outline">Rascunho</Badge>}
      </div>
      <button className="m-0 min-h-0 cursor-pointer justify-self-start border-0 bg-transparent p-0 text-left text-[0.8125rem] tabular-nums text-primary hover:underline focus-visible:outline-2 focus-visible:outline-ring" onClick={() => onDay(first)} type="button">{periodLabel(first, last)}</button>
      {training.lastDay > last && <span className="text-xs tabular-nums text-muted-foreground">{`Aberto até ${dayLabel(training.lastDay)}`}</span>}
    </li>
  );
}

/**
 * A company alone on the calendar: until when it is open, its trainings, and the way back to every company. The ways out
 * stay at the foot of the panel, in sight however many trainings the company has.
 */
export function CompanyPanel({ detail, down, onRetry, onDay, onLeave }: {
  detail: CalendarCompanyDetail | null; down: string; onRetry: () => unknown;
  /** Shows the month of a day of the company, still alone. */
  onDay: (day: string) => void;
  onLeave: () => void;
}) {
  const back = <Button onClick={onLeave} size="sm" variant="ghost">Mostrar todas</Button>;
  if (!detail) {
    return (
      <SidePanel foot={back} note={down ? undefined : <Waiting>Carregando...</Waiting>} title="Empresa">
        {down ? <ErrorNote retry={onRetry}>{down}</ErrorNote> : null}
      </SidePanel>
    );
  }

  const { company, trainings } = detail;
  return (
    <SidePanel
      foot={<div className="flex flex-wrap gap-2">
        <Button asChild size="sm" variant="outline"><Link to={`/platform/companies/${company.id}`}>Abrir empresa <ArrowRight aria-hidden="true" /></Link></Button>
        {back}
      </div>}
      note={company.openUntil ? `Empresa aberta até ${dayLabel(company.openUntil)}` : 'Empresa sem prazo'}
      title={<span data-no-translate>{company.name}</span>}
    >
      {trainings.length === 0
        ? <p className="m-0 text-sm text-muted-foreground">Nenhum treinamento desta empresa para mostrar.</p>
        : <ul className="m-0 grid list-none p-0">{trainings.map(training => <TrainingLine key={training.id} onDay={onDay} training={training} />)}</ul>}
    </SidePanel>
  );
}
