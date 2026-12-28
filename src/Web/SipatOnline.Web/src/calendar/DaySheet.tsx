import { ArrowRight } from 'lucide-react';
import type { CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { dayLabel } from '@/access/dates';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Sheet } from '@/components/ui/sheet';
import { plural } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { DayOf, Entry, OwnKind } from './calendarModel';
import { periodLabel, shortDay, weekdayAndDate } from './calendarWords';
import { ClosingRing, CompanySwatch, DayWhat } from './DayTip';

/** How many days of a training the sheet writes before it only counts the others. */
const mostDays = 12;

/** The days of a training that have a date, with the one the sheet is about marked in the company's colour. */
function Program({ entry, day, paint }: { entry: Entry; day: string; paint: CSSProperties | undefined }) {
  const { days } = entry.training;
  if (days.length === 0) return <p className="m-0 text-[0.8125rem] text-muted-foreground">Nenhum dia deste treinamento tem data.</p>;
  const left = days.length - mostDays;
  return (
    <ol aria-label="Dias com data" className="m-0 grid list-none gap-0.5 p-0" style={paint}>
      {days.slice(0, mostDays).map(one => (
        <li
          aria-current={one.date === day ? 'date' : undefined}
          className={cn('grid grid-cols-[2.75rem_minmax(0,1fr)] items-baseline gap-2 rounded-md px-2 py-1 text-[0.8125rem]', one.date === day ? 'bg-(--company-wash) font-semibold' : 'text-muted-foreground')}
          key={one.date}
        >
          <span className="tabular-nums">{shortDay(one.date)}</span>
          <span className="truncate text-foreground" data-no-translate="name">{one.title}</span>
        </li>
      ))}
      {left > 0 && <li className="px-2 py-1 text-xs font-semibold text-muted-foreground">{left === 1 ? 'e mais 1 dia' : `e mais ${left} dias`}</li>}
    </ol>
  );
}

/** One training of the day: whose it is, what the day is in it, its whole period, and the ways into it. */
function DayEntry({ entry, kind, day, paint }: { entry: Entry; kind: OwnKind; day: string; paint: CSSProperties | undefined }) {
  const { training, company } = entry;
  const home = `/platform/companies/${company.id}`;
  return (
    <li className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-3.5 rounded-xl border border-edge bg-card p-4">
      <CompanySwatch className="h-full w-1.5 rounded-full" draft={!training.isOut} paint={paint} />
      <div className="grid min-w-0 gap-3">
        <div className="flex min-w-0 items-center gap-3">
          <CompanyAvatar logo={company.logoReference} name={company.name} />
          <div className="grid min-w-0 gap-0.5">
            <strong className="truncate text-[0.9375rem] leading-snug font-extrabold tracking-[-0.01em]" data-no-translate>{company.name}</strong>
            <span className="truncate text-[0.8125rem] leading-snug text-muted-foreground" data-no-translate>{training.title}</span>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-x-2 gap-y-1.5">
          <span className="text-sm font-semibold"><DayWhat day={day} entry={entry} kind={kind} /></span>
          {!training.isOut && <Badge variant="outline">Rascunho</Badge>}
          {company.isDemo && <Badge variant="neutral">Demonstração</Badge>}
        </div>
        <dl className="m-0 grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 gap-y-1 text-[0.8125rem] [&_dd]:m-0 [&_dd]:tabular-nums [&_dt]:text-muted-foreground">
          <dt>Período</dt>
          <dd>{periodLabel(training.firstDay, training.lastDay)}</dd>
          <dt>Empresa aberta até</dt>
          <dd>{company.openUntil ? dayLabel(company.openUntil) : 'Sem prazo'}</dd>
        </dl>
        <Program day={day} entry={entry} paint={paint} />
        <div className="flex flex-wrap gap-2">
          <Button asChild size="sm" variant="outline"><Link to={`${home}/treinamentos/${training.id}`}>Abrir treinamento <ArrowRight aria-hidden="true" /></Link></Button>
          <Button asChild size="sm" variant="ghost"><Link to={home}>Abrir empresa</Link></Button>
        </div>
      </div>
    </li>
  );
}

/** A company that is only open on the day, its training over: until when, and the door to it. */
function StillOpen({ entry, day, paint }: { entry: Entry; day: string; paint: CSSProperties | undefined }) {
  return (
    <li className="flex min-w-0 items-center gap-3 rounded-lg px-1 py-1.5">
      <ClosingRing paint={paint} />
      <div className="grid min-w-0 flex-1 gap-px">
        <Link className="truncate text-sm font-semibold text-foreground no-underline hover:underline" to={`/platform/companies/${entry.company.id}`}>
          <span data-no-translate>{entry.company.name}</span>
        </Link>
        <span className="truncate text-xs text-muted-foreground" data-no-translate>{entry.training.title}</span>
      </div>
      <span className="shrink-0 text-xs tabular-nums text-muted-foreground">{entry.until === day ? 'Último dia aberto' : `Aberta até ${dayLabel(entry.until)}`}</span>
    </li>
  );
}

/**
 * A day, opened: every training that is on it, from the top line of the calendar down, with what the lines only hint at
 * (the titles, the dates, until when the company is open) and the doors to the company and to the training. Under them,
 * the companies that are only open on the day, which the calendar does not draw.
 */
export function DaySheet({ day, on, paints, onClose }: { day: string; on: DayOf; paints: ReadonlyMap<string, CSSProperties>; onClose: () => void }) {
  const { own, stillOpen } = on;
  const said = [
    own.length > 0 && plural(own.length, 'treinamento', 'treinamentos'),
    stillOpen.length > 0 && plural(stillOpen.length, 'empresa ainda aberta', 'empresas ainda abertas'),
  ].filter(Boolean);
  return (
    <Sheet className="[&_h2]:first-letter:uppercase" description={said.join(' · ')} onClose={onClose} title={weekdayAndDate(day)}>
      <div className="grid gap-5">
        {own.length > 0 && <ul className="m-0 grid list-none gap-3 p-0">
          {own.map(({ entry, kind }) => <DayEntry day={day} entry={entry} key={entry.training.id} kind={kind} paint={paints.get(entry.company.id)} />)}
        </ul>}
        {stillOpen.length > 0 && <section className="grid gap-1.5">
          <h3 className="m-0 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-muted-foreground">Empresas ainda abertas</h3>
          <ul className="m-0 grid list-none p-0">
            {stillOpen.map(entry => <StillOpen day={day} entry={entry} key={entry.training.id} paint={paints.get(entry.company.id)} />)}
          </ul>
        </section>}
      </div>
    </Sheet>
  );
}
