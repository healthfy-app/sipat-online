import { CalendarX2, Lock, LockOpen } from 'lucide-react';
import { useId } from 'react';
import { SegmentedControl } from '@/courseCatalog/SegmentedControl';
import { cn } from '@/lib/utils';
import { dayAndMonth, opensWhen } from '@/trainings/dayOpening';
import { addDays, isValidDate } from './model';
import { brasiliaToday } from '@/access/dates';

/*
 * When the days of a training open to the participants: all of them since it is published, or each on its own date.
 * One choice for the training: with cards where it is set up, small beside the dates on the board.
 */

const allAtOnce = 'Todos liberados';
const eachOnItsDate = 'Liberação progressiva';

/** How the choice is said where it is only read. */
export const openingLabel = (byDay: boolean): string => (byDay ? eachOnItsDate : allAtOnce);

/** The choice on the board, beside the start and the limit date. */
export function OpeningSwitch({ byDay, onChange, disabled }: { byDay: boolean; onChange: (byDay: boolean) => void; disabled?: boolean }) {
  return <div className="grid gap-1 text-xs font-semibold text-muted-foreground short:gap-0.5 max-[760px]:w-full" title={byDay
    ? 'Cada dia abre à meia-noite da sua data, no horário de Brasília, e fica aberto até a data limite.'
    : 'O treinamento pode ser feito até a data limite, mesmo depois do último dia.'}>
    <span aria-hidden="true">Liberação dos conteúdos</span>
    <SegmentedControl className="short:*:px-2 max-[760px]:flex max-[760px]:*:min-h-9 max-[760px]:*:flex-1" disabled={disabled} label="Liberação dos conteúdos"
      onChange={value => { if ((value === 'day') !== byDay) onChange(value === 'day'); }}
      options={[{ value: 'all', label: allAtOnce }, { value: 'day', label: eachOnItsDate }]} value={byDay ? 'day' : 'all'} />
  </div>;
}

/** Under the date of a day that opens on it: what the participants find there now. */
export function OpeningMark({ date, className }: { date: string; className?: string }) {
  const today = brasiliaToday();
  const dated = isValidDate(date);
  const open = dated && date <= today;
  const Icon = !dated ? CalendarX2 : open ? LockOpen : Lock;
  const when = opensWhen(date);
  return <p className={cn('m-0 flex min-w-0 items-center gap-1.5 rounded-md px-2 py-1 text-xs leading-snug font-semibold motion-safe:animate-rise-in max-[760px]:px-3 max-[760px]:py-2 max-[760px]:text-sm',
    !dated ? 'bg-warning-soft text-warning' : open ? 'bg-success-soft text-success' : 'bg-muted text-muted-foreground', className)}>
    <Icon aria-hidden="true" className="size-3.5 shrink-0" strokeWidth={2.4} />
    <span className="min-w-0 truncate">{!dated ? 'Sem data para abrir' : !open ? `Abre ${when === 'amanhã' ? when : dayAndMonth(date)}` : date === today ? 'Aberto hoje' : 'Aberto'}</span>
  </p>;
}

/** The choice where a new training is set up, with room to say what each is. */
export function OpeningCards({ byDay, onChange, dayCount, startDate, limit }: {
  byDay: boolean; onChange: (byDay: boolean) => void;
  dayCount: number;
  /** The first day, and the last one the training can be taken ('' when not chosen). */
  startDate: string; limit: string;
}) {
  const name = useId();
  const last = isValidDate(startDate) ? addDays(startDate, Math.max(0, dayCount - 1)) : '';
  const until = isValidDate(limit) && limit > last ? limit : last;
  const days = Array.from({ length: Math.min(Math.max(dayCount, 1), 7) }, (_, index) => index + 1);
  const option = (value: boolean, label: string, hint: string, opened: number) => <label
    className={cn('relative m-0 grid cursor-pointer content-start gap-2.5 rounded-2xl border p-4 transition-colors has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-ring',
      byDay === value ? 'border-primary bg-accent' : 'border-border hover:bg-muted')}>
    <span className="flex items-center gap-2.5">
      <input aria-label={label} checked={byDay === value} className="m-0 size-4 shrink-0 accent-[var(--brand-primary)] outline-none" name={name} onChange={() => onChange(value)} type="radio" />
      <strong className="text-sm font-semibold">{label}</strong>
    </span>
    {/* the days of the training, as they are for the participants halfway through it */}
    <span aria-hidden="true" className="flex gap-1">
      {days.map(day => <span className={cn('grid h-7 min-w-0 flex-1 place-items-center rounded-md text-xs font-bold tabular-nums transition-colors duration-200',
        day <= opened ? 'bg-primary text-primary-foreground' : 'border border-dashed border-border bg-card text-muted-foreground')} key={day}>
        {day <= opened ? day : <Lock className="size-3" strokeWidth={2.6} />}
      </span>)}
    </span>
    <span className="text-xs leading-relaxed text-muted-foreground">{hint}</span>
  </label>;

  return <fieldset className="m-0 grid gap-3 border-0 p-0">
    <legend className="p-0 pb-2.5 text-lg font-semibold">Como os dias abrem para os participantes?</legend>
    <div className="grid gap-3 sm:grid-cols-2">
      {option(false, allAtOnce, 'Todos os dias ficam abertos desde a publicação.', days.length)}
      {option(true, eachOnItsDate, 'O dia abre na data dele e os anteriores continuam abertos. Os próximos ficam com cadeado.', Math.ceil(days.length / 2))}
    </div>
    {byDay && <p aria-live="polite" className="m-0 text-xs leading-relaxed text-muted-foreground">{!isValidDate(startDate)
      ? 'Cada dia abre à meia-noite da sua data, no horário de Brasília.'
      : dayCount === 1
        ? `O dia abre em ${dayAndMonth(startDate)}, à meia-noite de Brasília, e fica aberto até ${dayAndMonth(until)}.`
        : `O dia 1 abre em ${dayAndMonth(startDate)} e o dia ${dayCount} em ${dayAndMonth(last)}, à meia-noite de Brasília. Todos ficam abertos até ${dayAndMonth(until)}.`}</p>}
  </fieldset>;
}
