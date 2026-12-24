import type { LearningLessonProgress, LearningActivity } from '@/api';
import { houseLessons } from '../learningHelpers';

/** "Extra · YouTube": the quiet mark of a video that is an appendix of the day. */
export function extraLabel(lesson: LearningLessonProgress): string {
  return lesson.provider ? `Extra · ${lesson.provider}` : 'Extra';
}

/** A YouTube or Vimeo video that counts: played in the provider's player, followed like ours. */
export function isExternalLesson(lesson: LearningLessonProgress): boolean {
  return !lesson.isBonus && !!lesson.provider && !!lesson.externalId;
}

/** Where a day stands. Only the house videos count; an extra never does. */
export interface DayStanding {
  /** The videos that count, in order. */
  counted: LearningLessonProgress[];
  hasExtras: boolean;
  completed: number;
  /** Videos finished out of the day's videos: the same count the company's reports use. */
  percentage: number;
  /** Every video that counts is finished. */
  isComplete: boolean;
  /** The number a house video has among the house videos (an extra has none). */
  numberOf: (lesson: LearningLessonProgress) => number;
}

export function dayStanding(lessons: LearningLessonProgress[]): DayStanding {
  const counted = houseLessons(lessons);
  const hasExtras = counted.length !== lessons.length;
  const completed = counted.filter(lesson => lesson.isCompleted).length;
  return {
    counted,
    hasExtras,
    completed,
    percentage: counted.length === 0 ? 0 : Math.round(completed * 100 / counted.length),
    isComplete: counted.length > 0 && completed === counted.length,
    numberOf: lesson => (hasExtras ? counted.findIndex(item => item.id === lesson.id) + 1 : lesson.position),
  };
}

/** A game of the day in the list of videos: it sits after one video (or before the first, with no video named). */
export interface DayPlaylistGame { id: string; title: string; outcome: 'completed' | 'skipped' | null; afterLessonId: string | null }

/** The games between the videos and after them, each after the last video that comes before it. */
export function playlistGamesOf(lessons: LearningLessonProgress[], activities: LearningActivity[]): DayPlaylistGame[] {
  return activities.filter(item => item.timeMilliseconds === null).map(item => ({
    id: item.id, title: item.module.title, outcome: item.outcome,
    afterLessonId: lessons.filter(lesson => lesson.position <= item.afterVideoCount).at(-1)?.id ?? null,
  }));
}

/** One step of the day, in the order of "Vídeos do dia": a video, or a game between the videos. */
export type DayStep = { kind: 'video'; lesson: LearningLessonProgress } | { kind: 'game'; id: string };

/** The videos of the day, each followed by the games that come after it; first, the games that come before any video. */
export function daySteps(lessons: LearningLessonProgress[], games: { id: string; afterLessonId: string | null }[]): DayStep[] {
  const gamesAfter = (lessonId: string | null) => games
    .filter(game => game.afterLessonId === lessonId)
    .map((game): DayStep => ({ kind: 'game', id: game.id }));
  return [...gamesAfter(null), ...lessons.flatMap((lesson): DayStep[] => [{ kind: 'video', lesson }, ...gamesAfter(lesson.id)])];
}

/** Where the person is in the day: at the video on stage, or at a game after it; and the step that comes next, if any. */
export interface DayPlace { gameId: string | null; next: DayStep | null }

/**
 * The place of who has this video on stage. `opened`: the games that opened since it came to the stage, in whatever way
 * (by themselves at its end, by the list, by "Próximo"). The last of the ones right after the video is where the person
 * is, so "Próximo" goes on from it and never brings back a game just left.
 */
export function dayPlace(steps: DayStep[], lessonId: string | undefined, opened: readonly string[]): DayPlace {
  const video = steps.findIndex(step => step.kind === 'video' && step.lesson.id === lessonId);
  if (video < 0) return { gameId: null, next: null };
  let at = video;
  let gameId: string | null = null;
  for (let index = video + 1; index < steps.length; index++) {
    const step = steps[index];
    if (step.kind === 'video') break;
    if (opened.includes(step.id)) { at = index; gameId = step.id; }
  }
  return { gameId, next: steps[at + 1] ?? null };
}

/** The first video after `lesson` not finished yet: the one the countdown over a finished video leads to. */
export function nextUnfinished(lessons: LearningLessonProgress[], lesson: LearningLessonProgress): LearningLessonProgress | undefined {
  return lessons.find(item => item.position > lesson.position && !item.isCompleted);
}
