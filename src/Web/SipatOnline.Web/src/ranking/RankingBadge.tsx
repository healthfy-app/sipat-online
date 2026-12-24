import { ChevronRight, Trophy } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getRanking } from '@/api';
import { keptAnswer } from '@/lib/keptAnswer';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';

/** Where the participant stands in the company: no position yet when they have not finished a game that counts. */
export interface Standing {
  position: number | null; points: number;
  /** How many places up since this device last showed it; only on the visit that finds it out. */
  rose?: number;
}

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

// only the person's own place is shown here, so none of the first ones is asked for
const kept = keptAnswer(() => getRanking('people', 'all', 'all', 0));
/** A game may have been played: the next badge asks again. */
export const forgetRankingStanding = kept.forget;

/**
 * Where the participant stands, read once for the welcome card (which shows it in one of two places, by the width of
 * the screen). Null only while the company keeps the ranking closed: someone with no points yet sees 0 and can open it.
 * It is asked for only once there is something on screen to show it in (`enabled`).
 */
export function useRankingStanding(participantId?: string, enabled = true): Standing | null {
  const [standing, setStanding] = useState<Standing | null>(() => remembered(participantId));

  useEffect(() => {
    if (!enabled) return;
    let active = true;
    kept.ask(participantId).then(ranking => {
      if (!active) return;
      const next = ranking.visible === false ? null
        : { position: ranking.me?.position ?? null, points: ranking.me?.points ?? 0 };
      const before = remembered(participantId)?.position ?? null;
      const rose = next && next.position !== null && before !== null && next.position < before ? before - next.position : 0;
      setStanding(next && rose ? { ...next, rose } : next);
      remember(participantId, next);
    }, () => undefined);
    return () => { active = false; };
  }, [participantId, enabled]);
  return enabled ? standing : null;
}

/**
 * The participant's place in the games ranking of the whole company, on the welcome card: a tap opens the ranking.
 * It is gold for who finished the training and silver for everyone else, whatever their place.
 * It moves with CSS only, so the page everyone opens does not download the animation library for it.
 */
export default function RankingBadge({ standing, gold = false, className }: {
  standing: Standing | null; className?: string;
  /** The participant finished the training. */
  gold?: boolean;
}) {
  if (!standing) return null;
  const ranked = standing.position !== null;
  const points = standing.points.toLocaleString('pt-BR');
  const rose = standing.rose ? `subiu ${standing.rose} ${standing.rose === 1 ? 'posição' : 'posições'}` : null;
  return <Link
    aria-label={ranked ? `Você está em ${standing.position}º lugar no ranking dos jogos, com ${points} pontos${rose ? `: ${rose}` : ''}. Abrir o ranking.` : 'Você tem 0 pontos no ranking dos jogos. Abrir o ranking.'}
    className={cn(
      'group relative inline-flex min-h-12 items-center gap-2.5 overflow-hidden rounded-full py-1.5 pr-3.5 pl-1.5 font-display no-underline',
      'shadow-[0_12px_26px_-14px_rgb(0_0_0/70%)] transition-transform duration-200 ease-out-soft motion-safe:animate-rise-in',
      'hover:-translate-y-0.5 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white',
      gold ? 'bg-signal text-(--rank-deep,var(--color-forest-deep))'
        : 'bg-linear-to-br from-mist-16 via-steel-115 to-steel-220 text-(--rank-deep,var(--color-forest-deep)) ring-1 ring-inset ring-white/60',
      className,
    )}
    to="/learning/ranking"
  >
    <span aria-hidden="true" className={cn(
      'grid h-9 min-w-9 place-items-center rounded-full px-2 text-base font-bold tabular-nums',
      'bg-(--rank-deep,var(--color-forest-deep))', gold ? 'text-signal' : 'text-steel-69', rose && 'motion-safe:animate-seal',
    )}>
      {ranked ? `${standing.position}º` : <Trophy className="size-[1.125rem]" />}
    </span>
    <span aria-hidden="true" className="grid text-left leading-[1.15]">
      <strong className="text-[0.9375rem] font-bold">{ranked ? 'no ranking dos jogos' : 'Ranking dos jogos'}</strong>
      <span className="font-rank text-[0.8125rem] font-normal opacity-85">{ranked ? `${points} pontos · ${rose ?? 'ver ranking'}` : '0 pontos · jogue para entrar'}</span>
    </span>
    <ChevronRight aria-hidden="true" className="size-4 shrink-0 transition-transform duration-200 group-hover:translate-x-0.5" />
    {/* a light passes over it from time to time */}
    <span aria-hidden="true" className={cn('pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent to-transparent motion-safe:block motion-safe:animate-shine',
      gold ? 'via-white/55' : 'via-white/85')} />
    {!gold && <>
      <Sparkle className="absolute top-1.5 right-7 size-2 text-white opacity-0 motion-safe:animate-twinkle" />
      <Sparkle className="absolute bottom-1.5 left-10 size-1.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:1100ms]" />
    </>}
  </Link>;
}
