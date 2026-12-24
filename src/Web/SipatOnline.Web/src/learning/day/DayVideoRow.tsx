import { Check, Play } from 'lucide-react';
import type { CSSProperties } from 'react';
import type { LearningLessonProgress } from '@/api';
import { cn } from '@/lib/utils';
import { formatDuration } from '../learningHelpers';
import { extraLabel } from './dayLessons';
import { PlayingBars } from './PlayingBars';
import { checked, checkIcon, copy, currentItem, doneMark, item, itemTitle, kindMark, mark, meta, otherItem, row } from './playlistStyles';

/** A video in the list of the day: its number (or check), how long it is and how much of it was watched. */
export function DayVideoRow({ lesson, index, section, current, playing, number, busy, onSelect }: {
  lesson: LearningLessonProgress;
  index: number;
  /** The section it starts, said over it; null when it starts none. */
  section: string | null | undefined;
  current: boolean;
  playing: boolean;
  number: number;
  busy: boolean;
  onSelect: (lesson: LearningLessonProgress) => void;
}) {
  return (
    <li className={row} style={{ '--i': index } as CSSProperties}>
      {section && <p className="m-0 mx-1 mt-[0.6rem] mb-[0.3rem] text-[0.75rem] font-extrabold tracking-[0.08em] text-ink-soft uppercase" data-no-translate="name">{section}</p>}
      <button
        aria-current={current ? 'step' : undefined}
        className={cn(item, current ? currentItem : otherItem)}
        disabled={busy}
        onClick={() => onSelect(lesson)}
        type="button"
      >
        <span aria-hidden="true" className={cn(mark, current && 'bg-signal', lesson.isCompleted && doneMark)}>
          {lesson.isBonus ? <Play className={cn('size-[0.9rem] stroke-[2.5]', lesson.isCompleted && checked)} /> : lesson.isCompleted ? <Check className={checkIcon} /> : current && playing
            ? <PlayingBars />
            : number}
        </span>
        <span className={copy}>
          <span className={itemTitle} data-no-translate>{lesson.title}</span>
          {lesson.isBonus
            ? <span className={cn(meta, 'font-medium')}><Play aria-hidden="true" className={cn(kindMark, 'fill-current')} />{extraLabel(lesson)}</span>
            : <span className={meta}>
              <Play aria-hidden="true" className={cn(kindMark, 'fill-current')} />
              {formatDuration(lesson.durationMilliseconds)}
              <span aria-hidden="true">·</span>
              {lesson.isCompleted ? 'Concluído' : lesson.watchedPercentage > 0 ? `${lesson.watchedPercentage}% assistido` : 'Não iniciado'}
            </span>}
          {!lesson.isBonus && !lesson.isCompleted && lesson.watchedPercentage > 0 && <span aria-hidden="true" className="mt-[0.2rem] h-[4px] overflow-hidden rounded-full bg-edge-mid">
            <span className="block h-full rounded-[inherit] bg-signal transition-[width] duration-600 ease-out" style={{ width: `${Math.min(100, Math.max(0, lesson.watchedPercentage))}%` }} />
          </span>}
        </span>
      </button>
    </li>
  );
}
