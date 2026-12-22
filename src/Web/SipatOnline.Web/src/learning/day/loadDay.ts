import { getAssignedLearningTrack, listAssignedLearningTracks, primeAntiforgeryToken, type LearningExperience, type LearningTrackCard } from '@/api';
import { isTrackId, resolveAssignedTrackId } from '../learningHelpers';
import { keptTracks } from '../useLearningHome';

export interface LoadedDay { tracks: LearningTrackCard[]; trackId: string; day: LearningExperience }

/**
 * The day of the address and the list of the person's days, in as few trips as it takes: the list the trainings' pages
 * read a moment ago serves as it is, and an id in the address (not a name) asks for the day beside the list instead of
 * after it. The token the first save needs is asked meanwhile, so it does not stand between the tap and the video.
 */
export async function loadDay(routeValue: string, participantId: string | undefined): Promise<LoadedDay> {
  void primeAntiforgeryToken();
  const early = isTrackId(routeValue) ? getAssignedLearningTrack(routeValue) : null;
  // a list that fails first leaves the day asked beside it unread: its refusal is not left unhandled
  early?.catch(() => undefined);
  const tracks = keptTracks(participantId) ?? await listAssignedLearningTracks();
  const trackId = resolveAssignedTrackId(routeValue, tracks);
  return { tracks, trackId, day: await (early ?? getAssignedLearningTrack(trackId)) };
}

/** The video the address asks for: `?video=` first, then `?lesson=` (where to resume). */
export function askedLesson<T extends { id: string }>(lessons: readonly T[], asked: { video: string | null; lesson: string | null }): T | undefined {
  return lessons.find(lesson => lesson.id === asked.video) ?? lessons.find(lesson => lesson.id === asked.lesson);
}
