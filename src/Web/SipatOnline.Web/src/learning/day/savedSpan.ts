import type { LearningLessonProgress } from '@/api';
import type { SaveReason, WatchedRange } from '@sipat/video-player';
import { isExternalLesson } from './dayLessons';

/** What of a save the player asked for goes to the server: the position, and the stretch watched when there is one. */
export function savedSpan(lesson: LearningLessonProgress, reason: SaveReason, positionMs: number, range: WatchedRange | null) {
  const clamp = (value: number) => Math.min(lesson.durationMilliseconds, Math.max(0, value));
  const positionMilliseconds = clamp(positionMs);
  if (range === null) return { positionMilliseconds, watched: null };
  const start = clamp(range.startMs);
  // a provider video that ended was watched to its end, even when the length typed in the editor was a bit longer
  const end = reason === 'ended' && isExternalLesson(lesson) ? lesson.durationMilliseconds : clamp(range.endMs);
  // a range that clamping leaves under 1 ms is saved as a position only
  return { positionMilliseconds, watched: end - start >= 1 ? { start, end } : null };
}
