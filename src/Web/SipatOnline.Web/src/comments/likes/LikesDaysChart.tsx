import { motion, useReducedMotion } from 'motion/react';
import { useState } from 'react';
import { type VideoLikeReport } from '@/api';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { plural, whole, calendarDay } from '@/lib/format';

const weekdayAndDate = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const asDate = (day: string) => new Date(`${day}T00:00:00Z`);

const said = (day: VideoLikeReport['days'][number]) => `${plural(day.likes, 'curtida', 'curtidas')} · ${weekdayAndDate.format(asDate(day.day))}`;

/** The likes of each day as thin bars, with the number of the day under the pointer. A bar opens the likes of its day. */
export function DaysChart({ days, title, onOpen }: { days: VideoLikeReport['days']; title: string; onOpen: (day: string) => void }) {
  const reduced = useReducedMotion();
  const [hover, setHover] = useState<number | null>(null);
  const top = Math.max(1, ...days.map(day => day.likes));
  const total = days.reduce((sum, day) => sum + day.likes, 0);
  const best = days.reduce((found, day) => (day.likes > found.likes ? day : found), days[0] ?? { day: '', likes: 0 });
  const marks = days.length > 1 ? [0, Math.floor((days.length - 1) / 2), days.length - 1] : [0];
  const shown = hover === null ? null : days[hover];
  return <section aria-labelledby="likes-days" className="grid gap-4 rounded-lg bg-card p-5 shadow-card">
    <header className="flex flex-wrap items-baseline justify-between gap-2">
      <h2 className="m-0 text-base font-semibold" id="likes-days">{title}</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">
        {total === 0 ? 'Nenhuma curtida nestes dias' : <>Melhor dia: <strong className="font-semibold text-foreground">{weekdayAndDate.format(asDate(best.day))}</strong> · {plural(best.likes, 'curtida', 'curtidas')}</>}
      </p>
    </header>
    <div className="relative">
      <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-0 flex items-center gap-2 text-[0.6875rem] text-muted-foreground tabular-nums">
        <span>{whole(top)}</span><span className="h-px flex-1 border-t border-dashed border-border" />
      </div>
      <div aria-labelledby="likes-days" className="flex h-40 items-end gap-[2px] border-b border-border pt-5" onMouseLeave={() => setHover(null)} role="group">
        {days.map((day, index) => {
          const bar = <motion.span animate={{ height: day.likes ? `${Math.max(4, day.likes / top * 100)}%` : '2px' }}
            className={cn('block w-full rounded-t-[4px] transition-colors duration-150', day.likes ? (hover === index ? 'bg-coral-401' : 'bg-heart') : 'bg-border')}
            initial={reduced ? false : { height: 0 }} transition={{ duration: 0.6, delay: reduced ? 0 : Math.min(index * 0.008, 0.4), ease: easeOut }} />;
          const frame = 'flex h-full min-w-0 flex-1 items-end';
          return day.likes === 0 ? <div aria-hidden="true" className={frame} key={day.day} onMouseEnter={() => setHover(index)}>{bar}</div>
            : <button aria-label={said(day)} className={cn(frame, 'm-0 min-h-0 cursor-pointer border-0 bg-transparent p-0 focus-visible:outline-2 focus-visible:outline-ring')} key={day.day}
              onBlur={() => setHover(null)} onClick={() => onOpen(day.day)} onFocus={() => setHover(index)} onMouseEnter={() => setHover(index)} type="button">{bar}</button>;
        })}
      </div>
      {shown && hover !== null && <div aria-hidden="true" className="pointer-events-none absolute -top-2 z-10 -translate-x-1/2 -translate-y-full rounded-lg bg-forest-deep px-2.5 py-1.5 text-xs whitespace-nowrap text-white shadow-overlay"
        style={{ left: `${(hover + 0.5) / days.length * 100}%` }}>
        <strong className="font-semibold tabular-nums">{plural(shown.likes, 'curtida', 'curtidas')}</strong> · {weekdayAndDate.format(asDate(shown.day))}
      </div>}
      <div aria-hidden="true" className="relative mt-1.5 h-4 text-[0.6875rem] text-muted-foreground tabular-nums">
        {marks.map((index, position) => days[index] && <span className={cn('absolute', position === 0 ? 'left-0' : position === marks.length - 1 ? 'right-0' : '-translate-x-1/2')}
          key={index} style={position > 0 && position < marks.length - 1 ? { left: `${(index + 0.5) / days.length * 100}%` } : undefined}>{calendarDay(days[index].day, true)}</span>)}
      </div>
    </div>
  </section>;
}
