import type { LearningActivity, LearningExperience, LearningLessonProgress, LearningTrackCard } from '@/api';
import { formatDayDate, getTrackDisplayTitle, isClosed, opensLine } from '../learningHelpers';
import { partWord } from '@/trainings/partWord';
import { dayPlace, dayStanding, daySteps, playlistGamesOf } from './dayLessons';

/** What the page of a day says and leads to, from what was read and where the person is. */
export function dayView({ experience, selectedLesson, assignedTracks, activities, openedGames }: {
  experience: LearningExperience;
  selectedLesson: LearningLessonProgress | null;
  assignedTracks: LearningTrackCard[];
  activities: LearningActivity[];
  openedGames: readonly string[];
}) {
  const currentIndex = experience.lessons.findIndex((lesson) => lesson.id === selectedLesson?.id);
  const previousLesson = currentIndex > 0 ? experience.lessons[currentIndex - 1] : null;
  const standing = dayStanding(experience.lessons);
  // the house video before the one on stage: a game placed there opens when this one starts
  const boundaryBefore = standing.hasExtras && selectedLesson && !selectedLesson.isBonus
    ? standing.counted.filter(item => item.position < selectedLesson.position).at(-1)?.position ?? 0
    : undefined;
  const trackTitle = getTrackDisplayTitle(experience.track.title);
  const dayTitle = experience.track.dayTitle ?? null;
  const dayPosition = experience.track.dayPosition ?? null;
  // "Dia" when the training has dates, "Módulo" when none of its parts has one
  const word = partWord(assignedTracks.filter(track => track.sipatEventId === experience.track.sipatEventId).map(track => track.dayDate).concat(experience.track.dayDate));
  const dayDate = formatDayDate(experience.track.dayDate);
  const playlistGames = playlistGamesOf(experience.lessons, activities);
  // where the person is in the list of the day, and what "Próximo" leads to: the next in it, a video or a game
  const steps = daySteps(experience.lessons, playlistGames);
  const place = dayPlace(steps, selectedLesson?.id, openedGames);
  // where to go when the day is over: the next day of the same SIPAT, or back to the week; a day still to come only says when
  const following = dayPosition === null ? undefined : assignedTracks.find(track =>
    track.sipatEventId === experience.track.sipatEventId && track.dayPosition === dayPosition + 1);
  const nextDay = following && !isClosed(following) ? following : undefined;
  const opening = following && isClosed(following) ? opensLine(following, word) : null;
  return { previousLesson, standing, boundaryBefore, trackTitle, dayTitle, dayPosition, word, dayDate, playlistGames, steps, place, nextDay, opening };
}

export type DayView = ReturnType<typeof dayView>;
