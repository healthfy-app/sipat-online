import { ChevronRight, Trophy } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getRanking } from '@/api';
import { cn } from '@/lib/utils';

/** Where the participant stands in the company: no position yet when they have not finished a game that counts. */
export interface Standing { position: number | null; points: number }

/** What the badge last showed, by person: it is back at once on the next visit, without waiting for the answer. */
const storageKey = (participantId: string) => `sipat:ranking-badge:${participantId}`;
function remembered(participantId?: string): Standing | null {
  if (!participantId) return null;
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey(participantId)) ?? 'null') as Standing | null;
    return saved && typeof saved.points === 'number' ? saved : null;
  } catch { return null; }
}
function remember(participantId: string | undefined, standing: Standing | null) {
  if (!participantId) return;
  try {
    if (standing) localStorage.setItem(storageKey(participantId), JSON.stringify(standing));
    else localStorage.removeItem(storageKey(participantId));
  } catch { /* no storage: the badge simply waits for the answer next time */ }
}

/**
 * Where the participant stands, read once for the welcome card (which shows it in one of two places, by the width of
 * the screen). Null while the company keeps the ranking closed or nobody has made a point yet: no badge shows.
 * It is asked for only once the card that shows it is on screen (`enabled`): a participant with no training started
 * does not ask.
 */
export function useRankingStanding(participantId?: string, enabled = true): Standing | null {
  const [standing, setStanding] = useState<Standing | null>(() => remembered(participantId));

  useEffect(() => {
    if (!enabled) return;
    let active = true;
    getRanking().then(ranking => {
      if (!active) return;
      const next = ranking.visible === false || ranking.ranked === 0 ? null
        : { position: ranking.me?.position ?? null, points: ranking.me?.points ?? 0 };
      setStanding(next);
      remember(participantId, next);
    }, () => undefined);
    return () => { active = false; };
  }, [participantId, enabled]);
  return enabled ? standing : null;
}

/**
 * The participant's place in the games ranking of the whole company, on the welcome card: a tap opens the ranking.
 * It moves with CSS only, so the page everyone opens does not download the animation library for it.
 */
export default function RankingBadge({ standing, className }: { standing: Standing | null; className?: string }) {
  if (!standing) return null;
  const ranked = standing.position !== null;
  const points = standing.points.toLocaleString('pt-BR');
  return <Link
    aria-label={ranked ? `Você está em ${standing.position}º lugar no ranking dos jogos, com ${points} pontos. Abrir o ranking.` : 'Abrir o ranking dos jogos'}
    className={cn(
      'group relative inline-flex min-h-12 items-center gap-2.5 overflow-hidden rounded-full py-1.5 pr-3.5 pl-1.5 font-display no-underline',
      'shadow-[0_12px_26px_-14px_rgb(0_0_0/70%)] transition-transform duration-200 ease-out-soft motion-safe:animate-rise-in',
      'hover:-translate-y-0.5 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white',
      ranked ? 'bg-signal text-forest-deep' : 'bg-white/12 text-white ring-1 ring-inset ring-white/25',
      className,
    )}
    to="/learning/ranking"
  >
    <span aria-hidden="true" className={cn(
      'grid h-9 min-w-9 place-items-center rounded-full px-2 text-base font-bold tabular-nums',
      ranked ? 'bg-forest-deep text-signal' : 'bg-signal text-forest-deep',
    )}>
      {ranked ? `${standing.position}º` : <Trophy className="size-[1.125rem]" />}
    </span>
    <span aria-hidden="true" className="grid text-left leading-[1.15]">
      <strong className="text-[0.9375rem] font-bold">{ranked ? 'no ranking dos jogos' : 'Ranking dos jogos'}</strong>
      <span className="font-rank text-[0.8125rem] font-normal opacity-85">{ranked ? `${points} pontos · ver ranking` : 'Jogue para entrar'}</span>
    </span>
    <ChevronRight aria-hidden="true" className="size-4 shrink-0 transition-transform duration-200 group-hover:translate-x-0.5" />
    {/* a light passes over it from time to time */}
    {ranked && <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />}
  </Link>;
}
