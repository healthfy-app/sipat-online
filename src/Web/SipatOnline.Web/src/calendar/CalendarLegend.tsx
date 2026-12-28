import { useState, type CSSProperties, type ReactNode } from 'react';
import type { CalendarCompany } from '@/api';
import { cn } from '@/lib/utils';
import { kindNames } from './calendarWords';
import { CompanySwatch } from './DayTip';

/** How many companies are named before the rest waits behind "mais". */
const usual = 8;

const quiet = 'm-0 inline-flex min-h-7 cursor-pointer items-center rounded-full border-0 bg-transparent px-2 text-[0.8125rem] transition-colors duration-150 focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring';

/**
 * Whose colour is whose, in one quiet line. Resting the pointer on a company lights it up on the calendar and paints the
 * days it stays open; a click leaves only the chosen ones.
 */
export function CalendarLegend({ companies, loaded, paints, only, onOnly, onLight }: {
  companies: CalendarCompany[];
  /** The answer came: with no company in it, the months are empty and the line says so. */
  loaded: boolean;
  paints: ReadonlyMap<string, CSSProperties>;
  /** The companies chosen; with none chosen, every one is on the calendar. */
  only: ReadonlySet<string>; onOnly: (only: ReadonlySet<string>) => void;
  onLight: (company: string | null) => void;
}) {
  const [whole, setWhole] = useState(false);
  // a chosen company stays in sight even when it is beyond the ones usually named
  const shown = whole ? companies : companies.filter((company, index) => index < usual || only.has(company.id));
  const toggle = (id: string) => {
    const next = new Set(only);
    if (!next.delete(id)) next.add(id);
    onOnly(next);
  };
  return (
    <div className="flex min-h-7 flex-wrap items-center gap-x-0.5 gap-y-0.5" onMouseLeave={() => onLight(null)}>
      {loaded && companies.length === 0 && <p className="m-0 px-2 text-[0.8125rem] text-muted-foreground">Nenhum treinamento nestes meses.</p>}
      {shown.map(company => {
        const on = only.has(company.id);
        return (
          <button
            aria-pressed={on}
            className={cn(quiet, 'max-w-full gap-2', on ? 'bg-muted font-bold text-forest' : 'font-medium text-ink-soft hover:bg-muted hover:text-forest', only.size > 0 && !on && 'opacity-50')}
            key={company.id}
            onBlur={() => onLight(null)}
            onClick={() => toggle(company.id)}
            onFocus={() => onLight(company.id)}
            onMouseEnter={() => onLight(company.id)}
            type="button"
          >
            <CompanySwatch paint={paints.get(company.id)} />
            <span className="truncate" data-no-translate>{company.name}</span>
          </button>
        );
      })}
      {companies.length > shown.length && <button className={cn(quiet, 'font-semibold text-primary hover:underline')} onClick={() => setWhole(true)} type="button">{`mais ${companies.length - shown.length}`}</button>}
      {whole && companies.length > usual && <button className={cn(quiet, 'font-semibold text-primary hover:underline')} onClick={() => setWhole(false)} type="button">Ver menos</button>}
      {only.size > 0 && <button className={cn(quiet, 'font-semibold text-primary hover:underline')} onClick={() => onOnly(new Set())} type="button">Mostrar todas</button>}
    </div>
  );
}

/** One drawing of the key and what it stands for. The drawings are in ink: they show a shape, not a company. */
function KeyItem({ children, mark }: { children: ReactNode; mark: ReactNode }) {
  return (
    <li className="inline-flex items-center gap-2 whitespace-nowrap">
      <span aria-hidden="true" className="inline-flex h-2.5 items-center">{mark}</span>
      {children}
    </li>
  );
}

/** How to read the calendar, under it: what each kind of line means, and where the last open day of a company is. */
export function CalendarKey() {
  return (
    <ul aria-label="Como ler o calendário" className="m-0 flex list-none flex-wrap items-center gap-x-5 gap-y-1.5 p-0 px-1 text-xs text-muted-foreground">
      <KeyItem mark={<span className="h-[7px] w-6 rounded-full bg-ink-soft" />}>{kindNames.day}</KeyItem>
      <KeyItem mark={<span className="h-[7px] w-6 rounded-full bg-ink-soft/25" />}>{kindNames.open}</KeyItem>
      <KeyItem mark={<span className="h-[7px] w-6 rounded-full border border-ink-soft bg-card" />}>Rascunho</KeyItem>
      <KeyItem mark={<span className="size-[7px] rounded-full border-[1.5px] border-ink-soft bg-card" />}>Último dia aberto da empresa</KeyItem>
      <li>Escolha uma empresa para ver até quando ela fica aberta.</li>
    </ul>
  );
}
