import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { formatDuration } from '@/learning/learningHelpers';
import type { NextStep } from './useNextStep';

/** The button into what comes next and, beside it, what it opens. */
export function HeroWayIn({ next, word }: { next: NextStep; word: string }) {
  const { lesson, resuming, minutesLeft, path, started, subject, problem } = next;
  return <div className="flex min-w-0 flex-wrap items-center gap-x-5 gap-y-3 min-[561px]:flex-nowrap">
    <Link className={cn('group inline-flex shrink-0 min-h-12 items-center gap-2.5 rounded-full bg-signal px-6 text-base font-extrabold text-forest-deep no-underline shadow-[0_14px_28px_-14px_--alpha(var(--color-signal)/60%)]',
      'transition-[background-color,scale] duration-200 ease-out hover:bg-gold-148 active:scale-[0.97] focus-visible:outline-3! focus-visible:outline-offset-3! focus-visible:outline-white!')} to={path}>
      {resuming ? 'Continuar vídeo' : started ? `Começar o ${word.toLocaleLowerCase('pt-BR')}` : 'Começar agora'}
      <ArrowRight aria-hidden="true" className="size-5 transition-[translate] duration-200 ease-out motion-safe:group-hover:translate-x-1" strokeWidth={2.5} />
    </Link>
    <div className="grid min-w-0 gap-0.5 max-[560px]:order-first">
      <p className="m-0 line-clamp-2 text-base leading-snug font-bold text-white" data-no-translate="name">{lesson?.title ?? subject}</p>
      {(resuming || problem) && <p className="m-0 text-[0.875rem] leading-snug font-medium text-white/80" role={problem ? 'status' : undefined}>
        {resuming && lesson
          ? `Parou em ${formatDuration(lesson.lastPlaybackPositionMilliseconds)}${minutesLeft === null ? '' : ` · faltam ${minutesLeft} min`}`
          : problem}
      </p>}
    </div>
  </div>;
}
