import type { VideoComment, VideoCommentPage, VideoLike } from './engagement/comments';
import { requestJson } from './http';
import type { LearningActivity, LearningExperience, LearningHome } from './learning';
import { queryString } from './query';
import type { LearningPlaybackSession } from './session';

// ---------- Modo observador ----------

/**
 * The trainings of a company as its people are served them, of nobody in particular, for the operation inside that company.
 * There is only what to read: what is done in those pages has nowhere to be sent.
 */
const observation = '/api/admin/observation';
const dayOf = (trackId: string): string => `${observation}/tracks/${trackId}`;
const videoOf = (trackId: string, lessonId: string): string => `${dayOf(trackId)}/lessons/${lessonId}`;

/** A video ready to play. No session comes with it: there is nobody to count what is watched for. */
export type ObservedVideo = Omit<LearningPlaybackSession, 'sessionId' | 'expiresAt'>;

export const getObservedHome = (): Promise<LearningHome> => requestJson<LearningHome>(`${observation}/home`);
export const getObservedDay = (trackId: string): Promise<LearningExperience> => requestJson<LearningExperience>(dayOf(trackId));
export const getObservedGames = (trackId: string): Promise<{ revisionId: string; items: LearningActivity[] }> =>
  requestJson(`${dayOf(trackId)}/activities`);
export const getObservedVideo = (trackId: string, lessonId: string): Promise<ObservedVideo> =>
  requestJson<ObservedVideo>(`${videoOf(trackId, lessonId)}/playback`);
export const getObservedLike = (trackId: string, lessonId: string): Promise<VideoLike> => requestJson<VideoLike>(`${videoOf(trackId, lessonId)}/like`);
/** The comments of a video, the newest first; with `before`, the ones older than that one. */
export const listObservedComments = (trackId: string, lessonId: string, before?: number): Promise<VideoCommentPage> =>
  requestJson<VideoCommentPage>(`${videoOf(trackId, lessonId)}/comments${queryString({ before })}`);
export const listObservedReplies = (commentId: number, after?: number): Promise<VideoComment[]> =>
  requestJson<VideoComment[]>(`${observation}/comments/${commentId}/replies${queryString({ after })}`);
