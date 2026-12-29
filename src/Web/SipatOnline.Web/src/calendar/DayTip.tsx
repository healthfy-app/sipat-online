import type { CSSProperties, ReactNode } from 'react';
import { plural } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { DayCell, Entry, OwnKind } from './calendarModel';
import { kindNames, weekdayAndDay } from './calendarWords';

/** How many lines the card of a day writes before it only counts the others. */
const most = 6;

/** The colour of a company beside its name: filled when the training is out, outlined while it is a draft. */
export function CompanySwatch({ paint, draft = false, className }: { paint: CSSProperties | undefined; draft?: boolean; className?: string }) {
  return <span aria-hidden="true" className={cn('inline-block size-2.5 shrink-0 rounded-[3px]', draft ? 'border-[1.5px] border-(--company) bg-(--company-wash)' : 'bg-(--company)', className)} style={paint} />;
}

/** The ring that stands for the last day a company is open, in its colour. */
export function ClosingRing({ paint, className }: { paint: CSSProperties | undefined; className?: string }) {
  return <span aria-hidden="true" className={cn('inline-block size-2.5 shrink-0 rounded-full border-2 border-(--company) bg-card', className)} style={paint} />;
}

/**
 * What a training is on a day, in words: the title of the day when it has a date, else what kind of day it is, and
 * whether it is the last one. A day nobody named is called "Dia 2" by the server, and that is a word of ours.
 */
export function DayWhat({ entry, day, kind }: { entry: Entry; day: string; kind: OwnKind }) {
  const title = kind === 'day' ? entry.dated.get(day) : undefined;
  const isLast = day === entry.training.lastDay;
  return (
    <>
      {title ? <span data-no-translate="name">{title}</span> : <span>{kindNames[kind]}</span>}
      {isLast && <span> · último dia</span>}
    </>
  );
}

function TipRow({ mark, company, children }: { mark: ReactNode; company: string; children: ReactNode }) {
  return (
    <li className="grid grid-cols-[auto_minmax(0,1fr)] items-start gap-x-2">
      <span className="flex h-[1.125rem] items-center">{mark}</span>
      <span className="grid min-w-0 gap-px">
        <strong className="truncate text-[0.8125rem] leading-snug font-semibold" data-no-translate>{company}</strong>
        <span className="truncate text-xs leading-snug text-muted-foreground">{children}</span>
      </span>
    </li>
  );
}

/**
 * The card of a day under the pointer: the trainings on it, from the top line down, in the colours of the lines; then
 * the companies that close on it; and how many more are only open, which the calendar does not draw.
 */
export function DayTip({ cell, paints }: { cell: DayCell; paints: ReadonlyMap<string, CSSProperties> }) {
  const lines = [...cell.slots.filter(slice => slice !== null), ...cell.rest];
  const rows = [
    ...lines.map(({ entry, kind }) => (
      <TipRow company={entry.company.name} key={entry.training.id} mark={<CompanySwatch draft={!entry.training.isOut} paint={paints.get(entry.company.id)} />}>
        <DayWhat day={cell.day} entry={entry} kind={kind} />
        {!entry.training.isOut && <span> · rascunho</span>}
      </TipRow>
    )),
    ...cell.closing.map(entry => (
      <TipRow company={entry.company.name} key={`closing-${entry.training.id}`} mark={<ClosingRing paint={paints.get(entry.company.id)} />}>Último dia aberto da empresa</TipRow>
    )),
  ];
  const hidden = rows.length - most;
  // a company that closes today is already named above: the count is of the ones that are only open
  const stillOpen = cell.stillOpen - cell.closing.filter(entry => entry.until > entry.training.lastDay).length;
  return (
    <div className="grid w-64 max-w-[80vw] gap-2">
      <p className="m-0 text-xs font-semibold text-muted-foreground first-letter:uppercase">{weekdayAndDay(cell.day)}</p>
      {rows.length > 0 && <ul className="m-0 grid list-none gap-2 p-0">{rows.slice(0, most)}</ul>}
      {hidden > 0 && <p className="m-0 text-xs font-semibold text-muted-foreground">{hidden === 1 ? 'e mais 1 linha' : `e mais ${hidden} linhas`}</p>}
      {stillOpen > 0 && <p className="m-0 text-xs text-muted-foreground">{plural(stillOpen, 'empresa ainda aberta', 'empresas ainda abertas')}</p>}
    </div>
  );
}
