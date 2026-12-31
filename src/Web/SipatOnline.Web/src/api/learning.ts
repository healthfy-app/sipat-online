import type { GameModule } from './games';
import { asOffline } from './apiError';
import { okJson, request, requestJson, takeBoot } from './http';
import { participationRows, type ParticipationTable } from './participationTable';
import { type LearningParticipantProgress, type Place, placeQuery } from './people';
import type { LearningPlaybackSession } from './session';

export interface LearningActivity {
  id: string;
  module: GameModule;
  afterVideoCount: number;
  lessonId: string | null;
  timeMilliseconds: number | null;
  outcome: 'completed' | 'skipped' | null;
}

export function getLearningActivities(trackId: string): Promise<{ revisionId: string; items: LearningActivity[] }> {
  return requestJson(`/api/learning/tracks/${trackId}/activities`);
}

/** What a finished game gave: its points and stars, and each question as it was answered (for the ranking and the company's numbers). */
export interface ActivityResult { score: number; stars: number; answers?: { index: number; correct: boolean; chosen?: number | null }[] }

/**
 * What goes with the outcome of a game. A checkpoint names its lesson: the server refuses it (409 `learning.activity.stale`)
 * when the list changed. `gameId` is the game that was on screen: the company may change the day meanwhile, and the answer
 * goes to that game.
 */
export interface PlayedActivity { lessonId?: string; result?: ActivityResult; gameId?: string }

export function saveLearningActivityOutcome(trackId: string, activityId: string, outcome: string,
  { lessonId, result, gameId }: PlayedActivity = {}): Promise<{ saved: boolean }> {
  return requestJson(`/api/learning/tracks/${trackId}/activities/${activityId}/outcome`, {
    method: 'PUT', body: JSON.stringify({
      outcome, ...(lessonId ? { lessonId } : {}), ...(gameId ? { gameId } : {}),
      ...(result ? { score: result.score, stars: result.stars, answers: result.answers ?? [] } : {}),
    }),
  });
}

/** What the participant says of a game on its result screen: liked it, did not, or took it back (null). */
export function saveLearningActivityReaction(trackId: string, activityId: string, liked: boolean | null, gameId?: string): Promise<{ saved: boolean }> {
  return requestJson(`/api/learning/tracks/${trackId}/activities/${activityId}/reaction`, { method: 'PUT', body: JSON.stringify({ liked, ...(gameId ? { gameId } : {}) }) });
}

export interface LearningTrackCard {
  id: string;
  sipatEventId: string;
  title: string;
  description: string | null;
  revisionNumber: number;
  lessonCount: number;
  completedLessonCount: number;
  progressPercentage: number;
  /** Day of the SIPAT program this course belongs to; absent when it was distributed on its own. */
  dayTitle?: string | null;
  dayPosition?: number | null;
  coursePosition?: number | null;
  /** yyyy-MM-dd, when the program gave the day a date. */
  dayDate?: string | null;
  /** Total length of the videos of the track. */
  durationMilliseconds?: number;
  /** The SIPAT (the year's week of training) the track belongs to. */
  sipatTitle?: string | null;
  sipatStartsAt?: string | null;
  sipatStatus?: 'Draft' | 'Published' | 'Cancelled' | null;
  sipatEndsAt?: string | null;
  /** The cover of the training, as its card in "Conteúdos" shows it; null when it has none. */
  sipatCoverUrl?: string | null;
  /** yyyy-MM-dd: when the day opens, in a training whose days open each on its own date; null when it is open since it was delivered. */
  opensOn?: string | null;
  /** It has not opened yet: it comes without its videos. */
  isLocked?: boolean;
}

export interface LearningLessonProgress {
  id: string;
  title: string;
  description: string | null;
  position: number;
  durationMilliseconds: number;
  lastPlaybackPositionMilliseconds: number;
  watchedPercentage: number;
  isCompleted: boolean;
  completedAt: string | null;
  sectionTitle?: string | null;
  watchedMilliseconds?: number;
  /** An extra (YouTube or Vimeo): never counts for progress. Missing in payloads from before external videos. */
  isBonus?: boolean;
  provider?: 'YouTube' | 'Vimeo' | null;
  externalId?: string | null;
  /** The picture of the video, as the library shows it; missing when the video has none. */
  thumbnailUrl?: string | null;
}

export interface LearningExperience {
  track: LearningTrackCard;
  lessons: LearningLessonProgress[];
}


export interface LearningProgress {
  lessonId: string;
  lastPlaybackPositionMilliseconds: number;
  durationMilliseconds: number;
  watchedPercentage: number;
  isCompleted: boolean;
  firstStartedAt: string;
  lastAccessedAt: string;
  completedAt: string | null;
}

export async function listLearningParticipation(place?: Place): Promise<LearningParticipantProgress[]> {
  return participationRows(await requestJson<ParticipationTable>(`/api/admin/learning/participation?table=true${placeQuery(place, false)}`));
}

export function listAssignedLearningTracks(): Promise<LearningTrackCard[]> {
  return requestJson<LearningTrackCard[]>('/api/learning/tracks');
}

/** The participant's home in one answer: every day assigned, and each with its videos and the progress in them. */
export interface LearningHome { tracks: LearningTrackCard[]; experiences: LearningExperience[] }
export async function getLearningHome(): Promise<LearningHome> {
  const home = (await takeBoot('home', okJson<LearningHome>)) ?? await requestJson<LearningHome>('/api/learning/home');
  // anything that is not the home (an older server, a proxy's page) is refused, and the caller asks the older way
  if (!Array.isArray(home?.tracks) || !Array.isArray(home?.experiences)) throw new Error('A resposta do treinamento veio incompleta.');
  return home;
}

export function getAssignedLearningTrack(trackId: string): Promise<LearningExperience> {
  return requestJson<LearningExperience>(`/api/learning/tracks/${trackId}`);
}

/**
 * Opens the playback session of a video. Its end comes in the time of this device: a phone with the wrong hour would
 * take a session just opened as over, and no video would play on it.
 */
export async function startLearningPlayback(
  trackId: string,
  lessonId: string,
): Promise<LearningPlaybackSession> {
  const response = await request(
    `/api/learning/tracks/${trackId}/lessons/${lessonId}/playback`,
    { method: 'POST', body: JSON.stringify({}) },
  );
  const serverNow = Date.parse(response.headers.get('Date') ?? '');
  const ahead = Number.isNaN(serverNow) ? 0 : Date.now() - serverNow;
  const session = await response.json().catch((error: unknown) => { throw asOffline(error); }) as LearningPlaybackSession;
  return { ...session, expiresAt: new Date(Date.parse(session.expiresAt) + ahead).toISOString() };
}

/**
 * The video's saves go with `keepalive`: the browser still delivers them after the page closes (the tab shut, the
 * phone's back button), which is when the player sends what was watched and not saved yet.
 */
export function saveLearningPosition(
  trackId: string,
  lessonId: string,
  positionMilliseconds: number,
): Promise<LearningProgress> {
  return requestJson<LearningProgress>(
    `/api/learning/tracks/${trackId}/lessons/${lessonId}/position`,
    {
      method: 'PUT',
      body: JSON.stringify({ positionMilliseconds }),
      keepalive: true,
    },
  );
}

/** A stretch of a video that was watched, and where the player is. */
export interface PlaybackRange { sessionId: string; startMilliseconds: number; endMilliseconds: number; positionMilliseconds: number }

export function recordLearningPlaybackRange(
  trackId: string,
  lessonId: string,
  { sessionId, startMilliseconds, endMilliseconds, positionMilliseconds }: PlaybackRange,
): Promise<LearningProgress> {
  return requestJson<LearningProgress>(
    `/api/learning/tracks/${trackId}/lessons/${lessonId}/ranges`,
    {
      method: 'POST',
      body: JSON.stringify({
        sessionId,
        startMilliseconds,
        endMilliseconds,
        positionMilliseconds,
      }),
      keepalive: true,
    },
  );
}
