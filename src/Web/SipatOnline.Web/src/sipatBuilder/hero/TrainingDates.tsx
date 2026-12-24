import { CalendarDays, LockOpen, type LucideIcon } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { LockTag } from '@/plans/PlanPieces';
import { isValidDate, type DaySlots } from '@/sipatBuilder/model';
import { openingLabel, OpeningSwitch } from '@/sipatBuilder/Opening';

/**
 * When a training runs, from its first day to its limit date (which can go past the last day), and how its days open.
 * Who builds it changes them here; who only sees it reads them, with the way to the upgrade when the plan holds them.
 */
export default function TrainingDates({ editable, busy, days, period, firstDate, lastDate, limit, opensByDay, onStart, onLimit, onOpensByDay, onChangeLocked }: {
  editable: boolean; busy: boolean; days: DaySlots[];
  /** The dates of a training already created, as they are read; null when there is none to show. */
  period: string | null;
  firstDate: string; lastDate: string; limit: string; opensByDay: boolean;
  onStart: (date: string) => void; onLimit: (date: string) => void; onOpensByDay: (byDay: boolean) => void;
  /** Offers the upgrade that changes them; without it they are only read. */
  onChangeLocked?: () => void;
}) {
  if (!editable) {
    if (!period) return null;
    const line = (Icon: LucideIcon, name: string, value: string, change: string) => <p className="m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
      <Icon aria-hidden="true" className="size-4 text-muted-foreground" />
      <span className="text-muted-foreground">{name}</span>
      <strong className="font-semibold">{value}</strong>
      {onChangeLocked && <Button aria-label={change} onClick={onChangeLocked} size="sm" variant="outline">Mudar <LockTag compact lock="stage" /></Button>}
    </p>;
    return <div className="grid gap-1.5 max-[760px]:w-full">
      {line(CalendarDays, 'Quando:', period, 'Mudar as datas do treinamento')}
      {line(LockOpen, 'Liberação dos conteúdos:', openingLabel(opensByDay), 'Mudar a liberação dos conteúdos')}
    </div>;
  }
  // the days still without the date they open on
  const unopened = opensByDay ? days.filter(day => !isValidDate(day.date)).length : 0;
  return <div className="grid gap-1.5 max-[760px]:w-full">
    <div className="flex flex-wrap items-end gap-3 short:gap-2">
      <label className="grid gap-1 text-xs font-semibold text-muted-foreground short:gap-0.5">Início
        <Input aria-label="Início do treinamento" className="h-9 w-auto text-sm short:h-8 short:min-h-8 short:w-29 short:px-1.5" disabled={busy} onChange={event => onStart(event.target.value)} type="date" value={firstDate} />
      </label>
      <label className="grid gap-1 text-xs font-semibold text-muted-foreground short:gap-0.5">Data limite
        <Input aria-label="Data limite do treinamento" className="h-9 w-auto text-sm short:h-8 short:min-h-8 short:w-29 short:px-1.5" disabled={busy || !lastDate} min={lastDate || undefined}
          onChange={event => onLimit(event.target.value)} type="date" value={limit} />
      </label>
      <OpeningSwitch byDay={opensByDay} disabled={busy} onChange={onOpensByDay} />
    </div>
    <p aria-live="polite" className="m-0 text-xs font-medium text-warning empty:hidden">{unopened > 0
      && `Falta a data de ${unopened === days.length ? 'todos os dias' : pluralize(unopened, 'dia', 'dias')}: cada um abre na sua.`}</p>
  </div>;
}
