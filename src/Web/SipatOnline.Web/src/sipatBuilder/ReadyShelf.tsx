import { Film } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { ReadyTraining } from '@/api';
import { Badge } from '@/components/ui/badge';
import { pluralize } from '@/courseEditor/courseFormat';
import { LockTag, PlanMedallion } from '@/plans/PlanPieces';
import { runtime } from '@/trainings/trainingFormat';
import { cascade } from '@/ui/motion';
import { cn } from '@/lib/utils';
import { trainingGrid } from '@/trainings/trainingGrid';
import { planOf } from '@/plans/offers';

const card = 'group flex h-full flex-col overflow-hidden rounded-[1.25rem] border text-foreground no-underline transition-[box-shadow,transform,border-color] duration-200 ease-out hover:-translate-y-1 hover:border-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring motion-reduce:hover:translate-y-0';

/**
 * The trainings the operation has ready, on a plan that takes them: each opens its grid, to be seen before it is used.
 * The last card is the way to one of the company's own, which another plan has.
 */
export default function ReadyShelf({ items, basePath }: { items: ReadyTraining[]; basePath: string }) {
  return <section aria-labelledby="ready-trainings" className="grid gap-3">
    <div className="grid gap-0.5">
      <h2 className="m-0 text-lg font-semibold tracking-tight" id="ready-trainings">Treinamentos prontos da SIPAT Online</h2>
      <p className="m-0 text-sm text-muted-foreground">Entre, veja a grade de cada dia e use na sua empresa.</p>
    </div>
    <ul className={cn(trainingGrid, cascade)}>
      {items.map(({ courseId, title, coverUrl, days, videos, durationMilliseconds }) => <li key={courseId}>
        <Link className={cn(card, 'border-border bg-card shadow-card hover:shadow-card-hover')} to={`${basePath}/nova?pronto=${courseId}`}>
          <span className="relative block aspect-video w-full overflow-hidden bg-forest">
            {coverUrl
              ? <img alt="" className="block size-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.03] motion-reduce:group-hover:scale-100" decoding="async" loading="lazy" src={coverUrl} />
              : <span aria-hidden="true" className="grid size-full place-items-center px-6 text-center text-xl leading-tight font-extrabold tracking-[-0.01em] text-white/90"><span className="line-clamp-3" data-no-translate>{title}</span></span>}
            <Badge className="absolute top-3 left-3" variant="success">Pronto</Badge>
          </span>
          <span className="grid w-full flex-1 content-start gap-2.5 px-5 pt-4 pb-3">
            <strong className="line-clamp-2 text-[1.0625rem] leading-[1.3] font-extrabold tracking-[-0.01em]" data-no-translate>{title}</strong>
            <span className="flex items-center gap-1.5 text-[0.8125rem] tabular-nums text-muted-foreground"><Film aria-hidden="true" className="size-4" />{pluralize(days.length, 'dia', 'dias')} · {pluralize(videos, 'vídeo', 'vídeos')}{durationMilliseconds > 0 && ` · ${runtime(durationMilliseconds)}`}</span>
            <span className="grid gap-1">
              {days.slice(0, 5).map((day, index) => <span className="flex min-w-0 items-baseline gap-2 text-[0.8125rem] leading-snug" key={index}>
                <span className="w-11 shrink-0 font-semibold text-primary">Dia {index + 1}</span><span className="min-w-0 truncate" data-no-translate="name" title={day.title}>{day.title}</span>
              </span>)}
              {days.length > 5 && <span className="text-[0.8125rem] text-muted-foreground">{`e mais ${pluralize(days.length - 5, 'dia', 'dias')}`}</span>}
            </span>
          </span>
          <span className="flex items-center border-t border-border px-4 py-3"><span className="rounded-full bg-primary px-3.5 py-1.5 text-[0.8125rem] font-bold text-primary-foreground">Ver a grade →</span></span>
        </Link>
      </li>)}
      <li>
        <Link className={cn(card, 'min-h-64 items-center justify-center gap-3 border-2 border-dashed border-border bg-transparent p-6 text-center hover:bg-accent/50')} to={`${basePath}/nova?montar=1`}>
          <PlanMedallion plan={planOf('grid')} />
          <strong className="text-lg leading-snug font-semibold tracking-tight">Montar do meu jeito</strong>
          <span className="max-w-64 text-sm leading-snug text-muted-foreground">Vídeo a vídeo, com os seus dias, nomes e capa. Entre e experimente.</span>
          <LockTag lock="grid" />
        </Link>
      </li>
    </ul>
  </section>;
}
