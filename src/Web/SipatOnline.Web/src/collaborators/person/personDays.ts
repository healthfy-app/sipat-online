import type { LearningLessonProgress, LearningParticipantReport, LearningTrackCard, OutcomeGame } from '@/api';

/** One day of a training as the person has it: the videos that count in it, and what they made of its games. */
export interface PersonDay {
  id: string;
  /** "Dia 2"; nothing in a training whose days have no number. */
  number: string | null;
  /** The name the day was given, when it says more than its number. */
  title: string | null;
  card: LearningTrackCard;
  videos: LearningLessonProgress[];
  games: OutcomeGame[];
}

/** The days of one training, in its order. Videos delivered out of any training come under no name. */
interface PersonTraining { id: string; title: string | null; days: PersonDay[] }

/** What the person made of the trainings on the panel, added up. */
export interface PersonTotals { days: number; daysDone: number; videos: number; videosDone: number; watchedMilliseconds: number; games: number }

function dayOf({ track, lessons }: LearningParticipantReport['tracks'][number], games: readonly OutcomeGame[]): PersonDay {
  const number = track.dayPosition == null ? null : `Dia ${track.dayPosition}`;
  const name = track.dayTitle ?? track.title;
  return {
    id: track.id, number, title: number && name.endsWith(number) ? null : name, card: track,
    // an extra never counts, and the numbers of the day are of the others
    videos: lessons.filter(lesson => !lesson.isBonus),
    games: games.filter(game => game.trackId === track.id),
  };
}

/** The trainings of a person, or only the one given, and the games of days they do not have any more. */
export function personTrainings(report: LearningParticipantReport, games: readonly OutcomeGame[], trainingId: string | null) {
  const trainings = new Map<string, PersonTraining>();
  for (const item of report.tracks) {
    const id = item.track.sipatEventId || '';
    if (trainingId !== null && id !== trainingId) continue;
    const training = trainings.get(id) ?? { id, title: item.track.sipatTitle || null, days: [] };
    training.days.push(dayOf(item, games));
    trainings.set(id, training);
  }
  const having = new Set(report.tracks.map(({ track }) => track.id));
  return { trainings: [...trainings.values()], loose: trainingId === null ? games.filter(game => !having.has(game.trackId)) : [] };
}

export const isDone = ({ card }: PersonDay) => card.lessonCount > 0 && card.completedLessonCount >= card.lessonCount;
export const hasBegun = ({ card, videos }: PersonDay) => card.completedLessonCount > 0 || videos.some(video => video.watchedPercentage > 0);

/** When the last video of a day that is done was finished. */
export function doneOn(day: PersonDay): string | null {
  const dates = isDone(day) ? day.videos.flatMap(video => video.completedAt ?? []).sort() : [];
  return dates.at(-1) ?? null;
}

/** The day to look at first: the one the person stopped in, or the only one there is. */
export function dayToShow(trainings: readonly PersonTraining[]): string | null {
  const days = trainings.flatMap(training => training.days);
  return (days.find(day => hasBegun(day) && !isDone(day)) ?? (days.length === 1 ? days[0] : undefined))?.id ?? null;
}

export function totalsOf(trainings: readonly PersonTraining[], loose: readonly OutcomeGame[]): PersonTotals {
  const days = trainings.flatMap(training => training.days);
  const sum = (each: (day: PersonDay) => number) => days.reduce((total, day) => total + each(day), 0);
  const played = (games: readonly OutcomeGame[]) => games.filter(game => game.outcome === 'completed').length;
  return {
    days: days.length, daysDone: days.filter(isDone).length,
    videos: sum(day => day.card.lessonCount), videosDone: sum(day => day.card.completedLessonCount),
    watchedMilliseconds: sum(day => day.videos.reduce((total, video) => total + (video.watchedMilliseconds ?? 0), 0)),
    games: sum(day => played(day.games)) + played(loose),
  };
}
