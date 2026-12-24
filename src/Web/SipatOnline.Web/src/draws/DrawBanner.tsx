import { Gift, Trophy } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import type { useDrawMoment } from './useDrawMoment';
import { plural } from '@/lib/format';

type Moment = ReturnType<typeof useDrawMoment>['moment'];

/**
 * The draw in the company's overview. `note`: a short mark in the line of the training on screen, in the week before
 * and for a week after the result is published. `card`: the big card on a training's last day (or after it, until the
 * draw is published). Nothing where it is off.
 */
export default function DrawBanner({ moment, part, to = '/admin/sorteio' }: { moment: Moment; part: 'note' | 'card'; to?: string }) {
  if (!moment) return null;
  if ((moment.kind === 'soon' || moment.kind === 'published') !== (part === 'note')) return null;
  // the training is the one beside it, so the mark only says what is going on
  if (moment.kind === 'soon') return <span className="inline-flex items-center gap-1.5 text-sm font-medium text-warning">
    <Gift aria-hidden="true" className="size-4" />Sorteio em {plural(moment.days, 'dia', 'dias')}
  </span>;
  if (moment.kind === 'published') return <Link className="inline-flex items-center gap-1.5 text-sm font-semibold text-success underline-offset-4 hover:underline" to={to}>
    <Trophy aria-hidden="true" className="size-4" />Ganhadores publicados
  </Link>;
  return <section className="flex flex-wrap items-center gap-4 rounded-2xl bg-[radial-gradient(120%_140%_at_0%_0%,var(--color-sipat)_0%,var(--color-forest-deep)_65%)] p-5 text-white shadow-card">
    <span className="grid size-12 shrink-0 place-items-center rounded-xl bg-signal/15"><Trophy aria-hidden="true" className="size-6 text-signal" /></span>
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="text-lg leading-tight">Hora do sorteio de encerramento</strong>
      <span className="text-sm text-white/75"><span data-no-translate>{moment.training.title}</span> {moment.kind === 'today' ? 'termina hoje.' : 'terminou.'} Sorteie os prêmios entre quem participou.</span>
    </div>
    <Button asChild className="bg-signal text-forest-deep hover:bg-signal/90"><Link to={to}>Abrir o sorteio</Link></Button>
  </section>;
}
