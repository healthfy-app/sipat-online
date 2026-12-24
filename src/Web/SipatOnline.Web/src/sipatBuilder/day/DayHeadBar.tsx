import { Pencil, Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { type PlanLock, whereItIs } from '@/plans/offers';
import { LockDot } from '@/plans/PlanPieces';
import { phoneField } from '@/sipatBuilder/board/boardCells';
import { shortDate, type DaySlots } from '@/sipatBuilder/model';

/** The first row of a day's head: the day, its weekday, its date and what is done with it; a column too thin for it puts the date below. */
export default function DayHeadBar({ day, index, word, color, held, undated, locked, readOnly, onlyDay, onDate, onRemove, onEdit, onLocked }: {
  day: DaySlots; index: number; word: string; color: string; held: boolean; undated: boolean; locked: boolean; readOnly: boolean;
  /** The training has no other day. */
  onlyDay: boolean;
  onDate: (date: string) => void; onRemove: () => void; onEdit?: () => void; onLocked?: (lock: PlanLock) => void;
}) {
  const name = `${word.toLowerCase()} ${index + 1}`;
  return (
    <div className="flex flex-wrap items-center gap-x-1 gap-y-1.5 min-[761px]:@min-[8.75rem]:flex-nowrap min-[761px]:@max-[13.125rem]:justify-between max-[760px]:gap-x-2">
      <span className="shrink-0 rounded-full px-1.5 py-0.5 text-[0.625rem] font-extrabold text-white max-[760px]:px-3 max-[760px]:py-1 max-[760px]:text-xs max-[760px]:tracking-[0.04em]" style={{ backgroundColor: color }}>{word.toUpperCase()} {index + 1}</span>
      {/* the date field shows the date; only the weekday is added here. The time of the day lives in the column footer. */}
      <span className="mr-auto min-w-0 truncate text-[0.6875rem] font-semibold text-muted-foreground capitalize min-[761px]:@max-[14.5rem]:hidden max-[760px]:text-[0.9375rem] max-[760px]:text-foreground">{shortDate(day.date).split(' ')[0]}</span>
      {!held && !undated && <Input aria-label={`Data do ${name}`} disabled={readOnly} className={cn('h-7 min-h-7 w-[5.75rem] min-w-0 px-1 text-[0.6875rem] tabular-nums [&::-webkit-calendar-picker-indicator]:m-0 [&::-webkit-calendar-picker-indicator]:size-3 [&::-webkit-calendar-picker-indicator]:p-0',
        'min-[761px]:@max-[8.75rem]:order-last min-[761px]:@max-[8.75rem]:w-full', phoneField, 'max-[760px]:order-last')} onChange={event => onDate(event.target.value)} type="date" value={day.date} />}
      <span className="flex shrink-0 items-center">
        {/* the same editor of "Mais opções", at hand on each day */}
        {onEdit && <Button aria-label={`Editar treinamento a partir do ${name}`} className={cn('min-[761px]:h-6 min-[761px]:min-h-6 min-[761px]:w-5.5', held ? 'relative' : 'min-[761px]:@max-[13.125rem]:hidden max-[760px]:hidden')} onClick={held ? () => onLocked?.('grid') : onEdit} size="icon-sm" title={held ? `Editar treinamento (${whereItIs('grid')})` : 'Editar treinamento'} variant="ghost"><Pencil />{held && <LockDot lock="grid" />}</Button>}
        {(held || !locked) && <Button aria-label={`Remover o ${name}`} className="relative min-[761px]:h-6 min-[761px]:min-h-6 min-[761px]:w-5.5 max-[760px]:-my-1.5 max-[760px]:-mr-2.5 max-[760px]:size-11 max-[760px]:min-h-11" disabled={onlyDay && !held} onClick={() => (held ? onLocked?.('grid') : onRemove())} size="icon-sm" title={held ? `Remover o dia (${whereItIs('grid')})` : undefined} variant="ghost"><Trash2 />{held && <LockDot className="max-[760px]:right-2 max-[760px]:bottom-2" lock="grid" />}</Button>}
      </span>
    </div>
  );
}
