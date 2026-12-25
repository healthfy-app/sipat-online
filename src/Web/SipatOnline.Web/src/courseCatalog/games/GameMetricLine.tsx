import { Star, ThumbsUp } from 'lucide-react';
import type { LibraryGameMetric } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';

/** How a game goes with who played it: people, stars and likes. */
export default function GameMetricLine({ metric }: { metric: LibraryGameMetric }) {
  const voted = metric.likes + metric.dislikes;
  return (
    <span className="flex flex-wrap items-center gap-x-3 gap-y-0.5 text-[0.8125rem] text-muted-foreground">
      <span className="tabular-nums">{pluralize(metric.players, 'pessoa jogou', 'pessoas jogaram')}</span>
      <span className="inline-flex items-center gap-1 tabular-nums"><Star aria-hidden="true" className="size-3.5 text-gold-193" fill="currentColor" />{metric.averageStars.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })} de 3</span>
      {voted > 0 && <span className="inline-flex items-center gap-1 tabular-nums"><ThumbsUp aria-hidden="true" className="size-3.5 text-success" />
        {Math.round(metric.likes / voted * 100)}% gostaram ({pluralize(voted, 'opinião', 'opiniões')})</span>}
    </span>
  );
}
