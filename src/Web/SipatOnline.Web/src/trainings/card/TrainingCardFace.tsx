import { Building2, CalendarDays, Film, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Badge } from '@/components/ui/badge';
import { cn } from '@/lib/utils';
import type { TrainingCardProps } from './TrainingCard';

/** The part of the card that opens the training: the cover with where it stands, and what it holds. */
export default function TrainingCardFace({ title, phase, cover, owner, period, stats, audience, ended, openTo, children }: Pick<TrainingCardProps,
  'title' | 'phase' | 'cover' | 'owner' | 'period' | 'stats' | 'audience' | 'openTo' | 'children'> & { ended: boolean }) {
  return (
    <Link aria-label={`Abrir ${title}`} className={cn('flex flex-1 flex-col text-foreground no-underline', ended && 'opacity-70 grayscale')} to={openTo}>
      <div className="relative aspect-video overflow-hidden bg-forest after:pointer-events-none after:absolute after:inset-x-0 after:bottom-0 after:h-1/3 after:bg-gradient-to-t after:from-forest-deep/45 after:to-transparent after:content-['']">
        {cover
          ? <img alt="" className="block size-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.03] motion-reduce:group-hover:scale-100" decoding="async" loading="lazy" src={cover} />
          // no photo yet: the name on the training's own color, instead of a stock picture that is the same on every card
          : <span aria-hidden="true" className="grid size-full place-items-center px-6 text-center text-xl leading-tight font-extrabold tracking-[-0.01em] text-white/90"><span className="line-clamp-3" data-no-translate>{title}</span></span>}
        <Badge className="absolute left-3 top-3 z-10" variant={phase.variant}>{phase.text}</Badge>
      </div>
      <div className="grid flex-1 content-start gap-1.5 px-5 pb-3 pt-4">
        {owner && <span className="inline-flex w-fit items-center gap-1 rounded-[0.3125rem] bg-accent px-1.5 text-[0.6875rem] font-bold text-primary"><Building2 aria-hidden="true" className="size-3" />{owner}</span>}
        <h3 className="m-0 line-clamp-2 min-h-[2.7em] text-[1.0625rem] font-extrabold leading-[1.3] tracking-[-0.01em] text-forest" data-no-translate>{title}</h3>
        {period && <p className="m-0 flex items-center gap-1.5 text-[0.8125rem] tabular-nums text-muted-foreground">
          <CalendarDays aria-hidden="true" className="size-4" />{period}
        </p>}
        <p className="m-0 flex items-center gap-1.5 text-[0.8125rem] tabular-nums text-muted-foreground">
          <Film aria-hidden="true" className="size-4" />{stats}
        </p>
        {audience && <p className="m-0 flex items-start gap-1.5 text-[0.8125rem] font-medium text-primary">
          <Users aria-hidden="true" className="mt-px size-4 shrink-0" /><span className="line-clamp-2">{audience}</span>
        </p>}
        {children}
      </div>
    </Link>
  );
}
