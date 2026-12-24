import { ChevronRight, Gift, Trophy } from 'lucide-react';
import { lazy, Suspense, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import type { MyDraw } from '@/api';
import { reloadForNewVersion } from '@/lib/newVersion';
import { cn } from '@/lib/utils';
import { mainDraw, markResultSeen, resultSeen } from './useMyDraws';
import { plural, brasiliaShortMoment } from '@/lib/format';

// the window, with the prizes and their photos, only comes to who opens it
const MyDrawDialog = lazy(() => import('./MyDrawDialog').catch(reloadForNewVersion));

/**
 * The draw beside the ranking on the welcome card (or on a training's page, for that training only): in yellow, with the
 * person's chances; once the result is out it opens by itself, once, and stays here to see again.
 */
export default function MyDrawBadge({ draws, sipatEventId, className }: { draws: MyDraw[]; sipatEventId?: string; className?: string }) {
  const draw = mainDraw(sipatEventId ? draws.filter(item => item.sipatEventId === sipatEventId) : draws);
  const [open, setOpen] = useState(false);
  useEffect(() => {
    if (draw?.stage === 'Published' && draw.inUrn && !resultSeen(draw)) { setOpen(true); markResultSeen(draw); }
  }, [draw]);
  if (!draw) return null;
  const published = draw.stage === 'Published';
  const line = published ? (draw.won ? 'Você ganhou · ver' : 'Ver ganhadores')
    : draw.scheduledAt ? `${brasiliaShortMoment(draw.scheduledAt)}${draw.inUrn ? ` · ${plural(draw.chances, 'chance', 'chances')}` : ''}`
    : draw.inUrn ? `${plural(draw.chances, 'chance', 'chances')} · ver` : 'Conclua os dias para entrar';
  const look = cn('group inline-flex min-h-12 cursor-pointer items-center gap-2.5 rounded-full border-0 bg-signal py-1.5 pr-3.5 pl-1.5 text-left font-display text-forest-deep',
      'shadow-[0_12px_26px_-14px_rgb(0_0_0/70%)] transition-transform duration-200 ease-out motion-safe:animate-rise-in hover:-translate-y-0.5 active:scale-[0.97]',
      'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white', className);
  const inside = <>
      <span aria-hidden="true" className="grid size-9 place-items-center rounded-full bg-forest-deep text-signal">
        {published ? <Trophy className="size-[1.125rem]" /> : <Gift className="size-[1.125rem]" />}
      </span>
      <span className="grid leading-[1.15]">
        <strong className="text-[0.9375rem] font-bold" data-no-translate={!published && draw.name ? true : undefined}>{published ? 'Resultado do sorteio' : (draw.name ?? 'Sorteio de encerramento')}</strong>
        <span className="text-[0.8125rem] opacity-85">{line}</span>
      </span>
      <ChevronRight aria-hidden="true" className="size-4 shrink-0 transition-transform duration-200 group-hover:translate-x-0.5" />
  </>;
  // a draw with its hour has a screen of its own, with the countdown and the winners as they come out
  return <>
    {draw.drawId && draw.scheduledAt
      ? <Link className={cn(look, 'no-underline')} to={`/learning/sorteio/${draw.drawId}`}>{inside}</Link>
      : <button className={look} onClick={() => setOpen(true)} type="button">{inside}</button>}
    {open && <Suspense fallback={null}><MyDrawDialog draw={draw} onClose={() => setOpen(false)} /></Suspense>}
  </>;
}
