import { CalendarDays, ChartNoAxesGantt, ChevronLeft, ChevronRight, List, SlidersHorizontal, type LucideIcon } from 'lucide-react';
import type { CalendarCompany } from '@/api';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuCheckboxItem, DropdownMenuContent, DropdownMenuLabel, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { heroAction } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import { monthLabel } from './calendarWords';
import type { View } from './calendarView';
import { CompanySearch } from './CompanySearch';
import { addMonths } from './months';

/** A choice is written, or drawn too: where there is no room for the word, the drawing stays, and `label` says it to who does not see it. */
interface Choice<Value> { value: Value; label: string; icon?: LucideIcon }

/** A few choices of which one is on, side by side in one pill. The words of the ones that are drawn show from a wide screen up. */
function Segments<Value extends string | number>({ label, value, choices, onChange }: {
  label: string; value: Value; choices: Choice<Value>[]; onChange: (value: Value) => void;
}) {
  return (
    <div aria-label={label} className="inline-flex shrink-0 rounded-full border border-edge-strong bg-paper p-0.5" role="group">
      {choices.map(({ value: own, label: name, icon: Icon }) => (
        <button
          aria-pressed={own === value}
          className={cn(
            'm-0 inline-flex min-h-8 cursor-pointer items-center rounded-full border-0 text-[0.8125rem] font-semibold whitespace-nowrap transition-[background-color,color,box-shadow] duration-150',
            'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
            Icon ? 'gap-1.5 px-2.5 xl:px-3' : 'px-3',
            own === value ? 'bg-white text-forest shadow-panel' : 'bg-transparent text-ink-soft hover:text-forest',
          )}
          key={own}
          onClick={() => onChange(own)}
          title={Icon ? name : undefined}
          type="button"
        >
          {Icon && <Icon aria-hidden="true" className="size-4" />}
          <span className={cn(Icon && 'max-xl:sr-only')}>{name}</span>
        </button>
      ))}
    </div>
  );
}

/** What the bar changes: each one says the new value, and the page puts it where it is kept. */
export interface ToolbarActions {
  /** The month to show; null goes back to the current one. */
  onMonth: (month: string | null) => void;
  onSearch: (search: string) => void;
  /** Enter in the search: the first company found is the one wanted. */
  onEnter: () => void;
  /** The company alone on the calendar is left, and every company is back. */
  onLeave: () => void;
  onView: (view: View) => void;
  onDrafts: (shown: boolean) => void;
  onDemos: (shown: boolean) => void;
}

/**
 * The bar that moves the calendar, in one line: a month back or forward, the month by name, the way back to today, the
 * search of a company, and the way to see the month: its timeline, its weeks or its list. What is rarely changed (drafts,
 * demonstrations) waits in a menu. On a phone it is two lines, the month over the search.
 */
export function CalendarToolbar({ month, search, view, drafts, demos, isCurrent, alone, chosen, actions }: {
  month: string; search: string; view: View; drafts: boolean;
  /** Whether demonstrations are shown; null when no company of the year is one, and there is nothing to choose. */
  demos: boolean | null;
  /** The month is the current one. */
  isCurrent: boolean;
  /** A company is alone on the calendar; `chosen` is it, once its name came. */
  alone: boolean; chosen: CalendarCompany | null;
  actions: ToolbarActions;
}) {
  const filtered = !drafts || demos === true;
  return (
    <>
      <div className="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-2">
        <div className="flex items-center gap-1">
          <Button aria-label="Mês anterior" className={heroAction} onClick={() => actions.onMonth(addMonths(month, -1))} size="icon-sm" variant="outline"><ChevronLeft /></Button>
          <Button aria-label="Próximo mês" className={heroAction} onClick={() => actions.onMonth(addMonths(month, 1))} size="icon-sm" variant="outline"><ChevronRight /></Button>
        </div>
        <p aria-live="polite" className="m-0 text-[0.9375rem] font-bold tracking-[-0.01em] text-forest first-letter:uppercase">{monthLabel(month)}</p>
        {!isCurrent && <Button className="rounded-full" onClick={() => actions.onMonth(null)} size="sm" variant="ghost">Hoje</Button>}
      </div>
      <div className="flex min-w-0 items-center gap-2 max-sm:w-full">
        <CompanySearch alone={alone} chosen={chosen} onEnter={actions.onEnter} onLeave={actions.onLeave} onSearch={actions.onSearch} search={search} />
        <Segments<View>
          choices={[{ value: 'timeline', label: 'Linha do tempo', icon: ChartNoAxesGantt }, { value: 'month', label: 'Mês', icon: CalendarDays }, { value: 'list', label: 'Lista', icon: List }]}
          label="Como ver"
          onChange={actions.onView}
          value={view}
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
