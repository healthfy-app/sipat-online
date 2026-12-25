import { Lock } from 'lucide-react';
import type { LearningTrackCard } from '@/api';
import { getTrackDisplayTitle, opensLine } from '@/learning/learningHelpers';

/** All that is open was watched: when the next day opens, in the place of the way in. */
export function HeroWaiting({ waiting, word, started }: { waiting: LearningTrackCard; word: string; started: boolean }) {
  return <div className="flex min-w-0 items-center gap-3.5 rounded-2xl bg-white/8 py-3 pr-5 pl-3 shadow-[inset_0_0_0_1px_rgb(255_255_255/14%)]" role="status">
    <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-full bg-signal text-forest-deep"><Lock className="size-5" strokeWidth={2.5} /></span>
    <div className="grid min-w-0 gap-0.5">
      <p className="m-0 text-base leading-snug font-bold text-white">{opensLine(waiting, word)}</p>
      <p className="m-0 line-clamp-2 text-[0.875rem] leading-snug font-medium text-white/80">{started ? 'Você está em dia.' : <span data-no-translate="name">{getTrackDisplayTitle(waiting.dayTitle ?? waiting.title)}</span>}</p>
    </div>
  </div>;
}
