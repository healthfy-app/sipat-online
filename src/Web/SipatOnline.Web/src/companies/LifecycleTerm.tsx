import { Lock } from 'lucide-react';
import { dayLabel } from '@/access/dates';
import { cn } from '@/lib/utils';
import type { LifeCompany } from './lifecycleLook';
import { periodProgress, termFigure, type TermTone } from './termFigure';

const tones: Record<TermTone, { tile: string; bar: string }> = {
  open: { tile: 'bg-success-soft text-success', bar: 'bg-emerald-500' },
  soon: { tile: 'bg-orange-50 text-orange-700', bar: 'bg-orange-500' },
  ended: { tile: 'bg-destructive-soft text-destructive', bar: 'bg-destructive' },
};

/**
 * Where the company stands on its term, large: the main line ("Aberta até 17/01/2027") and, beside it, the days left in
 * the colour of the moment. The bar of the term is drawn only when the records say the day it started.
 */
export default function LifecycleTerm({ life, start }: { life: LifeCompany; start: string | null }) {
  const figure = termFigure(life);
  const until = life.company.accessUntil;
  const tone = figure.tone ? tones[figure.tone] : null;
  const progress = start && until && figure.left !== null ? { ...periodProgress(start, until), start } : null;
  if (!figure.title) return null;
  return <div className="flex flex-wrap items-center justify-between gap-x-8 gap-y-4">
    <div className="grid min-w-0 flex-[1_1_20rem] content-center gap-2">
      <p className="m-0 text-[1.625rem] leading-tight font-semibold tracking-[-0.02em] text-balance max-sm:text-xl">{figure.title}</p>
      {figure.detail && <p className="m-0 text-sm text-muted-foreground">{figure.detail}</p>}
      {progress && tone && <div className="mt-1 grid max-w-xl gap-1.5">
        <span aria-hidden="true" className="block h-2 overflow-hidden rounded-full bg-muted">
          <span className={cn('block h-full rounded-full motion-safe:transition-[width] motion-safe:duration-700 motion-safe:ease-out-soft', tone.bar)} style={{ width: `${Math.max(2, progress.percent)}%` }} />
        </span>
        <span className="flex justify-between gap-3 text-xs text-muted-foreground tabular-nums">
          <span>Dia {progress.day} de {progress.days}</span><span>desde {dayLabel(progress.start)}</span>
        </span>
      </div>}
    </div>
    {tone && <p className={cn('m-0 grid min-w-32 justify-items-center gap-0.5 rounded-xl px-5 py-3 text-center', tone.tile)}>
      {figure.tone === 'ended' ? <><Lock aria-hidden="true" className="size-7" /> <span className="text-sm font-semibold">encerrada</span></>
        : figure.left === 0 ? <><span className="text-xs font-medium">vence</span> <strong className="text-[2.25rem] leading-none font-semibold tracking-tight">hoje</strong></>
          : <>
            <span className="text-xs font-medium">{figure.left === 1 ? 'falta' : 'faltam'}</span>{' '}
            <strong className="text-[2.5rem] leading-none font-semibold tracking-tight tabular-nums">{figure.left}</strong>{' '}
            <span className="text-xs font-medium">{figure.left === 1 ? 'dia' : 'dias'}</span>
          </>}
    </p>}
  </div>;
}
