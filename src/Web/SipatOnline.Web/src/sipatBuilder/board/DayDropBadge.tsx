import { cn } from '@/lib/utils';
import type { Subject } from '@/sipatBuilder/model';

/** What the drop would do, said over the day while something is dragged. */
export default function DayDropBadge({ isOver, preview, subject }: {
  isOver: boolean; preview: string;
  /** The assunto being dragged, whose own name is not to be translated. */
  subject: Subject | undefined;
}) {
  return <span aria-hidden="true" className={cn('pointer-events-none absolute -top-2.5 left-1/2 z-10 max-w-[90%] -translate-x-1/2 truncate rounded-full px-2.5 py-0.5 text-[0.6875rem] font-bold whitespace-nowrap shadow-card transition-colors max-[760px]:hidden',
    isOver ? 'bg-primary text-primary-foreground' : 'bg-card text-primary')} data-no-translate={(preview && preview === subject?.title) || undefined}>{preview || 'Solte aqui'}</span>;
}
