import { vi } from 'vitest';

export const getAssignedTrack = vi.fn();
export const listAssignedTracks = vi.fn();
export const startPlayback = vi.fn();
export const savePosition = vi.fn();
export const recordRange = vi.fn();
export const sendQuality = vi.fn();
export const primeToken = vi.fn();
export const listComments = vi.fn();
export const sendComment = vi.fn();

/** What stands for `./api` in these tests. */
export const learningApi = () => ({
  ApiError: class ApiError extends Error {
    constructor(message: string, public readonly status: number, public readonly code?: string) {
      super(message);
    }
  },
  getAssignedLearningTrack: getAssignedTrack,
  listAssignedLearningTracks: listAssignedTracks,
  // these tests walk the page through the list and each day's own call: a home that sends no video with its days
  getLearningHome: async () => ({ tracks: await listAssignedTracks(), experiences: [] }),
  startLearningPlayback: startPlayback,
  saveLearningPosition: savePosition,
  // the double keeps what was saved in a row, which is how the tests of the player read it
  recordLearningPlaybackRange: (trackId: string, lessonId: string, range: { sessionId: string; startMilliseconds: number; endMilliseconds: number; positionMilliseconds: number }) =>
    recordRange(trackId, lessonId, range.sessionId, range.startMilliseconds, range.endMilliseconds, range.positionMilliseconds),
  sendPlaybackQuality: sendQuality,
  primeAntiforgeryToken: primeToken,
  getLearningActivities: vi.fn().mockResolvedValue({ revisionId: 'revision-1', items: [] }),
  listVideoComments: listComments,
  sendVideoComment: sendComment,
  // nobody liked anything yet
  getVideoLike: () => Promise.resolve({ liked: false, count: 0, comment: null }),
  saveVideoLike: () => Promise.resolve({ liked: true, count: 1, comment: null }),
  listMyVideoReactions: () => Promise.resolve([]),
  getMyProfile: () => Promise.resolve({ picture: null }),
  // the welcome card asks for the place in the games ranking: closed here, so no badge shows
  getMyStanding: () => Promise.resolve({ visible: false }),
  // and for the prize draw of its trainings: the company has none
  listMyDraws: () => Promise.resolve([]),
});
