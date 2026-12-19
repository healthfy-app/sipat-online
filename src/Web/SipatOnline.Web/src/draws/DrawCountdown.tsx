import { AnimatePresence, motion } from 'motion/react';
import { Trophy } from 'lucide-react';
import { cn } from '@/lib/utils';
import type { DrawLink } from './drawClock';
import type { TimeLeft } from './drawTimeline';

const two = (value: number) => String(value).padStart(2, '0');
const label = 'text-[0.6875rem] font-bold tracking-[0.2em] text-white/55 uppercase sm:text-xs';
const arrival = { duration: 0.34, ease: [0.16, 1, 0.3, 1] as const };

/** One figure of the countdown, in a cell of its own width: the old one leaves upwards as the new one comes from below. */
function Figure({ value, still }: { value: string; still: boolean }) {
  return <span className="relative inline-grid h-[1.08em] w-[0.64em] place-items-center overflow-hidden">
    {still ? value : <AnimatePresence initial={false} mode="popLayout">
      <motion.span animate={{ y: 0, opacity: 1 }} exit={{ y: '-55%', opacity: 0 }} initial={{ y: '55%', opacity: 0 }} key={value} transition={arrival}>{value}</motion.span>
    </AnimatePresence>}
  </span>;
}

function Tile({ value, name, still, size }: { value: string; name: string; still: boolean; size: string }) {
  return <div className="grid justify-items-center gap-2 sm:gap-3">
    <span className={cn('flex items-center rounded-[1.25rem] bg-white/[0.07] px-[0.2em] py-[0.14em] font-display leading-none font-semibold text-white ring-1 ring-white/12 ring-inset sm:rounded-[1.75rem]',
      'shadow-[inset_0_1px_0_rgb(255_255_255/14%),0_28px_50px_-28px_rgb(0_0_0/80%)]', size)}>
      {value.split('').map((figure, place) => <Figure key={place} still={still} value={figure} />)}
    </span>
    <span className={label}>{name}</span>
  </div>;
}

/** The last minute: the seconds alone, large, inside a ring that empties; in the last ten they turn gold. */
function LastMinute({ left, still }: { left: number; still: boolean }) {
  const urgent = left <= 10;
  return <div className="relative grid size-[min(72vw,20rem)] place-items-center sm:size-[min(46vh,23rem)]">
    <svg aria-hidden="true" className="absolute inset-0 size-full -rotate-90" viewBox="0 0 120 120">
      <circle className="stroke-white/10" cx="60" cy="60" fill="none" r="54" strokeWidth="4" />
      <circle className={cn('transition-[stroke-dashoffset,stroke] duration-1000 ease-linear motion-reduce:transition-none', urgent ? 'stroke-signal' : 'stroke-(--rank-tint)')}
        cx="60" cy="60" fill="none" pathLength={100} r="54" strokeDasharray="100" strokeDashoffset={100 - (left / 60) * 100} strokeLinecap="round" strokeWidth="4" />
    </svg>
    <div className="grid justify-items-center gap-1">
      <span className={cn('relative inline-grid place-items-center font-display text-[clamp(5rem,30vw,10rem)] leading-none font-bold tabular-nums transition-colors duration-500', urgent ? 'text-signal' : 'text-white')}>
        {still ? left : <AnimatePresence initial={false} mode="popLayout">
          <motion.span animate={{ scale: 1, opacity: 1 }} exit={{ scale: 0.92, opacity: 0 }} initial={{ scale: urgent ? 1.3 : 1.1, opacity: 0.2 }} key={left} transition={arrival}>{left}</motion.span>
        </AnimatePresence>}
      </span>
      <span className={label}>{left === 1 ? 'segundo' : 'segundos'}</span>
    </div>
  </div>;
}

/**
 * The time left until the draw: days (when there are any), hours, minutes and seconds, each in its tile; in the last
 * minute, the seconds alone. It only shows what it is given: the seconds turn with the server's clock.
 */
export function DrawCountdown({ left, still }: { left: TimeLeft; still: boolean }) {
  const said = [left.days > 0 ? `${left.days} ${left.days === 1 ? 'dia' : 'dias'}` : null, left.hours > 0 ? `${left.hours} h` : null, `${left.minutes} min`].filter(Boolean).join(', ');
  if (left.total <= 60) return <div aria-label={`Faltam ${left.total} segundos`} role="timer"><LastMinute left={left.total} still={still} /></div>;
  const tiles = [
    ...(left.days > 0 ? [{ value: two(left.days), name: left.days === 1 ? 'dia' : 'dias' }] : []),
    { value: two(left.hours), name: left.hours === 1 ? 'hora' : 'horas' },
    { value: two(left.minutes), name: 'min' },
    { value: two(left.seconds), name: 'seg' },
  ];
  // four tiles side by side still fit a phone
  const size = tiles.length > 3 ? 'text-[clamp(2.125rem,10.5vw,7rem)]' : 'text-[clamp(2.5rem,13vw,8rem)]';
  return <div aria-label={`Faltam ${said}`} className="flex items-start justify-center gap-2 sm:gap-4" role="timer">
    {tiles.map(tile => <Tile key={tile.name} name={tile.name} size={size} still={still} value={tile.value} />)}
  </div>;
}

const brasilia = new Intl.DateTimeFormat('pt-BR', { timeZone: 'America/Sao_Paulo', hour: '2-digit', minute: '2-digit', second: '2-digit' });

/** The clock every screen follows: Brasília's hour by the server, with a light that beats while the screen is in step. */
export function DrawClockPill({ second, link }: { second: number; link: DrawLink }) {
  const lost = link === 'lost';
  return <p className="m-0 inline-flex max-w-full items-center gap-2 rounded-full bg-white/[0.07] py-1.5 pr-3.5 pl-3 text-[0.8125rem] text-white/70 ring-1 ring-white/10 ring-inset"
    title="O relógio desta tela segue o do servidor: o sorteio começa no mesmo segundo para todos.">
    <span aria-hidden="true" className="relative grid size-2 shrink-0 place-items-center">
      {!lost && <span className="absolute inset-0 rounded-full bg-mint motion-safe:animate-ping" />}
      <span className={cn('relative size-2 rounded-full', lost ? 'bg-signal' : 'bg-mint')} />
    </span>
    {link === 'opening' ? 'Acertando o relógio...' : <>
      <span>{lost ? 'Sem conexão' : 'Hora de Brasília'}</span>
      <strong className="font-display font-semibold text-white tabular-nums">{brasilia.format(second * 1000)}</strong>
      <span className="max-sm:hidden">{lost ? '· o relógio continua' : '· a mesma em todas as telas'}</span>
    </>}
  </p>;
}

/** The urn being drawn, or about to show its winners: a trophy inside a ring that turns. */
export function DrawOrb({ title, line }: { title: string; line: string }) {
  return <div className="grid justify-items-center gap-6">
    <div className="relative grid size-[min(52vw,13rem)] place-items-center">
      <span aria-hidden="true" className="absolute inset-0 rounded-full border-[3px] border-dashed border-signal/70 motion-safe:animate-spin motion-safe:[animation-duration:7s]" />
      <span aria-hidden="true" className="absolute inset-5 rounded-full bg-signal/10 motion-safe:animate-ping motion-safe:[animation-duration:1.8s]" />
      <span aria-hidden="true" className="absolute inset-5 rounded-full bg-white/[0.07] ring-1 ring-white/15 ring-inset" />
      <Trophy aria-hidden="true" className="relative size-[34%] text-signal" />
    </div>
    <div className="grid justify-items-center gap-2">
      <strong className="font-display text-[clamp(1.75rem,6vw,3rem)] leading-[1.08] font-bold text-balance text-white tabular-nums">{title}</strong>
      <span className="max-w-md text-[0.9375rem] text-white/70 sm:text-base">{line}</span>
    </div>
  </div>;
}
