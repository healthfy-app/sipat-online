import { ArrowRight, Trophy, X } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { dayRing } from './dayStyles';

const card = 'group/done relative grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-3 rounded-[18px] border border-solid px-5 py-4 motion-safe:animate-day-pop max-[641px]:order-3 max-[641px]:grid-cols-[auto_minmax(0,1fr)]';
const quietCard = 'border-[color-mix(in_srgb,var(--color-action)_30%,transparent)] bg-action-soft text-forest';
// the day was finished now, in this visit: the card is the dark stage, with the yellow line of the brand
const liveCard = 'border-transparent text-white [background:linear-gradient(120deg,var(--color-forest),var(--color-forest-deep))]';
const underline = "relative inline-block pb-[0.35rem] after:absolute after:right-0 after:bottom-0 after:left-0 after:h-[2px] after:origin-left after:rounded-full after:bg-signal after:content-[''] motion-safe:after:animate-brand-line motion-safe:after:[animation-delay:500ms]";

/** Every video of the day watched: the trophy, and where to go next. */
export function DayDone({ word, position, action, closeKey, note, live }: {
  word: string; position: number | null; action: ReactNode;
  /** The day was finished now, in this visit: the card comes dark, with the mark of the brand (the gear and the line). */
  live?: boolean;
  /** What comes next when it cannot be gone to yet: "Dia 4 abre amanhã". */
  note?: string | null;
  /** When given, the card has an X, and once closed it stays closed for this key (the day) in this browser. */
  closeKey?: string;
}) {
  const stored = closeKey ? `sipat:day-done-closed:${closeKey}` : null;
  const [closed, setClosed] = useState(() => {
    if (!stored) return false;
    try { return localStorage.getItem(stored) === '1'; } catch { return false; }
  });
  if (closed) return null;
  return <section aria-label={position !== null ? `${word} concluído` : 'Tudo assistido'} className={cn(card, live ? liveCard : quietCard, stored && 'pr-12')} data-live={live || undefined} role="status">
    {stored && <button aria-label="Fechar o aviso" className="absolute top-2 right-2 grid size-9 cursor-pointer place-items-center rounded-full border-0 bg-transparent text-current opacity-70 transition hover:bg-black/5 hover:opacity-100 focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-signal"
      onClick={() => {
        setClosed(true);
        try { localStorage.setItem(stored, '1'); } catch { /* closed for now only */ }
      }} title="Fechar" type="button"><X aria-hidden="true" className="size-5" /></button>}
    <span aria-hidden="true" className={cn('grid size-11 place-items-center', live ? 'rounded-[0.75rem] bg-white' : 'rounded-full bg-action text-white motion-safe:animate-day-trophy')}>
      {/* finished now: the gear of the brand opens in the place of the trophy */}
      {live ? <img alt="" className="block size-[1.9rem] motion-safe:animate-brand-turn motion-safe:[animation-delay:120ms]" src="/favicon.svg" /> : <Trophy className="size-[1.4rem]" />}
    </span>
    <div>
      <strong className={cn('text-[1.0625rem] font-extrabold', live && underline)}>{position !== null ? `${word} ${position} concluído!` : 'Tudo assistido!'}</strong>
      <p className={cn('m-0 text-[0.9375rem]', live ? 'mt-[0.3rem] text-white/82' : 'mt-[0.1rem]')}>Você assistiu a todos os vídeos. {note ? `O ${note}.` : 'Pode rever qualquer um quando quiser.'}</p>
    </div>
    {action}
  </section>;
}

/** Where to go from the card: a link, or a button where nothing is left behind (the preview). */
export function DayAction({ children, className, ...to }: { children: ReactNode; className?: string } & ({ to: string } | { onClick: () => void })) {
  // the "!" beats the participant's "font: inherit" on every button
  const classes = cn('group/action inline-flex min-h-11 items-center gap-[0.4rem] rounded-[12px] bg-forest px-[1.1rem] py-0 text-[0.9375rem]! font-bold! whitespace-nowrap text-white no-underline max-[641px]:col-span-full max-[641px]:justify-center',
    'group-data-live/done:bg-signal group-data-live/done:text-forest-deep', dayRing, className);
  const content = <>{children} <ArrowRight aria-hidden="true" className="size-[1.1rem] transition-[transform] duration-200 ease-out-soft motion-safe:group-hover/action:[transform:translateX(4px)]" /></>;
  return 'to' in to
    ? <Link className={classes} to={to.to}>{content}</Link>
    : <button className={cn(classes, 'cursor-pointer border-0')} onClick={to.onClick} type="button">{content}</button>;
}
