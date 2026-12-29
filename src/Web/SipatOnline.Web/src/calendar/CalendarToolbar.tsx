import { CalendarDays, ChevronLeft, ChevronRight, List, SlidersHorizontal, type LucideIcon } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuCheckboxItem, DropdownMenuContent, DropdownMenuLabel, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { heroAction } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import { spans, type Span } from './calendarView';
import { monthLabel } from './calendarWords';
import { addMonths } from './months';

const spanNames: Record<Span, string> = { 1: 'Mês', 3: '3 meses', 6: '6 meses', 12: 'Ano' };

/** A choice is written, or drawn: then `label` says it to who does not see the drawing. */
interface Choice<Value> { value: Value; label: string; icon?: LucideIcon }

/** A few choices of which one is on, side by side in one pill. */
function Segments<Value extends string | number>({ label, value, choices, onChange }: {
  label: string; value: Value; choices: Choice<Value>[]; onChange: (value: Value) => void;
}) {
  return (
    <div aria-label={label} className="inline-flex rounded-full border border-edge-strong bg-paper p-0.5" role="group">
      {choices.map(({ value: own, label: name, icon: Icon }) => (
        <button
          aria-label={Icon ? name : undefined}
          aria-pressed={own === value}
          className={cn(
            'm-0 inline-flex min-h-8 cursor-pointer items-center rounded-full border-0 text-[0.8125rem] font-semibold whitespace-nowrap transition-[background-color,color,box-shadow] duration-150',
            'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
            Icon ? 'px-2.5' : 'px-3',
            own === value ? 'bg-white text-forest shadow-panel' : 'bg-transparent text-ink-soft hover:text-forest',
          )}
          key={own}
          onClick={() => onChange(own)}
          title={Icon ? name : undefined}
          type="button"
        >
          {Icon ? <Icon aria-hidden="true" className="size-4" /> : name}
        </button>
      ))}
    </div>
  );
}

/** What the bar changes: each one says the new value, and the page puts it in the address. */
export interface ToolbarActions {
  /** The first month to show; null goes back to the current one. */
  onMonth: (month: string | null) => void;
  onSpan: (span: Span) => void;
  onList: (list: boolean) => void;
  onDrafts: (shown: boolean) => void;
  onDemos: (shown: boolean) => void;
}

/**
 * The bar that moves the calendar, in one line: a month back or forward, the months on the screen by name, the way back
 * to today, how many months, and the list in the place of the drawing. What is rarely changed (drafts, demonstrations)
 * waits in a menu.
 */
export function CalendarToolbar({ month, span, list, drafts, demos, isCurrent, actions }: {
  month: string; span: Span; list: boolean; drafts: boolean;
  /** Whether demonstrations are shown; null when no company of these months is one, and there is nothing to choose. */
  demos: boolean | null;
  /** These months already start in the current one. */
  isCurrent: boolean;
  actions: ToolbarActions;
}) {
  const last = addMonths(month, span - 1);
  const filtered = !drafts || demos === true;
  return (
    <>
      <div className="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-2">
        <div className="flex items-center gap-1">
          <Button aria-label="Mês anterior" className={heroAction} onClick={() => actions.onMonth(addMonths(month, -1))} size="icon-sm" variant="outline"><ChevronLeft /></Button>
          <Button aria-label="Próximo mês" className={heroAction} onClick={() => actions.onMonth(addMonths(month, 1))} size="icon-sm" variant="outline"><ChevronRight /></Button>
        </div>
        <p aria-live="polite" className="m-0 flex min-w-0 flex-wrap items-baseline gap-x-1.5 text-[0.9375rem] font-bold tracking-[-0.01em] text-forest">
          <span className="first-letter:uppercase">{monthLabel(month)}</span>
          {span > 1 && <><span aria-hidden="true" className="font-normal text-ink-soft">–</span><span>{monthLabel(last)}</span></>}
        </p>
        {!isCurrent && <Button className="rounded-full" onClick={() => actions.onMonth(null)} size="sm" variant="ghost">Hoje</Button>}
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <Segments choices={spans.map(value => ({ value, label: spanNames[value] }))} label="Meses mostrados" onChange={actions.onSpan} value={span} />
        <Segments
          choices={[{ value: 'calendar', label: 'Calendário', icon: CalendarDays }, { value: 'list', label: 'Lista', icon: List }]}
          label="Como ver"
          onChange={value => actions.onList(value === 'list')}
          value={list ? 'list' : 'calendar'}
        />
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button aria-label="O que mostrar" className={cn(heroAction, 'relative')} size="icon-sm" title="O que mostrar" variant="outline">
              <SlidersHorizontal />
              {filtered && <span aria-hidden="true" className="absolute -top-0.5 -right-0.5 size-2 rounded-full bg-primary ring-2 ring-white" />}
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent>
            <DropdownMenuLabel>Mostrar no calendário</DropdownMenuLabel>
            <DropdownMenuCheckboxItem checked={drafts} onCheckedChange={actions.onDrafts}>Rascunhos</DropdownMenuCheckboxItem>
            {demos !== null && <DropdownMenuCheckboxItem checked={demos} onCheckedChange={actions.onDemos}>Empresas de demonstração</DropdownMenuCheckboxItem>}
          </DropdownMenuContent>
        </DropdownMenu>
      </div>
    </>
  );
}
