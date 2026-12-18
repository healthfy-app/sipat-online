import { Gift, Trophy } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import { plural } from './drawWords';
import type { useDrawMoment } from './useDrawMoment';

type Moment = ReturnType<typeof useDrawMoment>['moment'];

/**
 * The draw in the company's overview. `note`: a short mark in the line of the training on screen, in the week before
 * and for a week after the result is published. `card`: the big card on a training's last day (or after it, until the
 * draw is published). Nothing where it is off.
 */
export default function DrawBanner({ moment, part, to = '/admin/sorteio' }: { moment: Moment; part: 'note' | 'card'; to?: string }) {
  if (!moment) return null;
  if ((moment.kind === 'soon' || moment.kind === 'published') !== (part === 'note')) return null;
  if (moment.kind === 'soon') return <p className="m-0 inline-flex items-center gap-2 justify-self-start rounded-full bg-signal/15 px-3 py-1.5 text-sm">
    <Gift aria-hidden="true" className="size-4 text-warning" />Sorteio de <strong className="font-semibold">{moment.training.title}</strong> em {plural(moment.days, 'dia', 'dias')}
  </p>;
  if (moment.kind === 'published') return <p className="m-0 inline-flex items-center gap-2 justify-self-start rounded-full bg-success-soft px-3 py-1.5 text-sm text-success">
    <Trophy aria-hidden="true" className="size-4" />Ganhadores de <strong className="font-semibold">{moment.training.title}</strong> publicados
    <Link className="font-semibold text-success underline-offset-4 hover:underline" to={to}>Ver</Link>
  </p>;
  return <section className="flex flex-wrap items-center gap-4 rounded-2xl bg-[radial-gradient(120%_140%_at_0%_0%,#14694b_0%,#0b241f_65%)] p-5 text-white shadow-card">
    <span className="grid size-12 shrink-0 place-items-center rounded-xl bg-signal/15"><Trophy aria-hidden="true" className="size-6 text-signal" /></span>
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="text-lg leading-tight">Hora do sorteio de encerramento</strong>
      <span className="text-sm text-white/75">{moment.training.title} {moment.kind === 'today' ? 'termina hoje.' : 'terminou.'} Sorteie os prêmios entre quem participou.</span>
    </div>
    <Button asChild className="bg-signal text-[#0b241f] hover:bg-signal/90"><Link to={to}>Abrir o sorteio</Link></Button>
  </section>;
}
