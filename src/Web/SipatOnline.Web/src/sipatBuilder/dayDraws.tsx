import { Gift, Plus, Trophy } from 'lucide-react';
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { listScheduledDraws, type Draw } from '@/api';
import ScheduleDrawDialog, { type ScheduleDay } from '@/draws/ScheduleDrawDialog';
import { cn } from '@/lib/utils';
import { shortDate, type DaySlots } from './model';

/**
 * The draws set ahead on each day of a training, in its board in Conteúdos: under the day's name, each draw with its hour
 * (a trophy once drawn), and "Sorteio" to set one more. Only where the company has the draw on and the training was
 * saved; a day not saved yet, or without a date, cannot have one.
 */
export function useDayDraws({ sipatId, days, word, enabled }: { sipatId: string | null | undefined; days: DaySlots[]; word: string; enabled: boolean }) {
  const [draws, setDraws] = useState<Draw[] | null>(null);
  const [open, setOpen] = useState<{ dayId: string; draw: Draw | null } | null>(null);
  const load = useCallback(() => {
    if (!sipatId || !enabled) { setDraws(null); return; }
    // a company with the draw off answers with a refusal: nothing shows
    listScheduledDraws(sipatId).then(setDraws, () => setDraws(null));
  }, [sipatId, enabled]);
  useEffect(load, [load]);

  const choices = useMemo<ScheduleDay[]>(() => days.flatMap((day, index) => (day.id && day.date
    ? [{ id: day.id, date: day.date, label: `${word} ${index + 1} · ${shortDate(day.date)}` }] : [])), [days, word]);

  const slot = (index: number): ReactNode => {
    const day = days[index];
    if (!draws || !sipatId || !day) return null;
    const mine = draws.filter(draw => draw.day?.id === day.id);
    const can = !!day.id && !!day.date;
    return <div className="grid gap-1" data-part="draws">
      {mine.map(draw => {
        const done = draw.status !== 'Scheduled';
        return <button className={cn('m-0 flex min-h-8 w-full items-center gap-1.5 rounded-md border px-2 py-1 text-left text-xs font-semibold transition-colors',
          done ? 'cursor-default border-success/40 bg-success/10 text-success' : 'cursor-pointer border-signal/60 bg-signal/15 text-[#5a4a00] hover:bg-signal/30 dark:text-signal')}
          disabled={done} key={draw.id} onClick={() => setOpen({ dayId: day.id!, draw })} title={done ? 'Sorteio feito: os ganhadores estão na tela Sorteio' : 'Abrir o sorteio programado'} type="button">
          {done ? <Trophy aria-hidden="true" className="size-3.5 shrink-0" /> : <Gift aria-hidden="true" className="size-3.5 shrink-0" />}
          <span className="min-w-0 flex-1 truncate">{draw.name}</span>
          <span className="shrink-0 tabular-nums opacity-80">{draw.time}</span>
        </button>;
      })}
      <button className="m-0 flex min-h-8 w-full cursor-pointer items-center justify-center gap-1 rounded-md border border-dashed border-border bg-transparent px-2 py-1 text-xs font-medium text-muted-foreground transition-colors hover:border-primary hover:text-primary disabled:cursor-not-allowed disabled:opacity-60"
        disabled={!can} onClick={() => day.id && setOpen({ dayId: day.id, draw: null })}
        title={can ? 'Programar um sorteio neste dia' : 'Salve o dia e dê uma data a ele para programar um sorteio'} type="button">
        <Plus aria-hidden="true" className="size-3.5" />Sorteio
      </button>
      {open && open.dayId === day.id && <ScheduleDrawDialog dayId={open.dayId} days={choices} draw={open.draw}
        onClose={() => setOpen(null)} onSaved={() => { setOpen(null); load(); }} sipatEventId={sipatId} />}
    </div>;
  };
  return { slot };
}
