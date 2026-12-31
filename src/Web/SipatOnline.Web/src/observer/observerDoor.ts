import {
  getObservedDay, getObservedGames, getObservedHome, getObservedLike, getObservedVideo, listObservedComments, listObservedReplies,
  type MyVideoReaction, type VideoLike,
} from '@/api';
import type { GameOutcome } from '@/games/gameKit';
import type { LearnerDays, LearnerDoor, LearnerGames, LearnerLikes, LearnerPlayback } from '@/learning/door/learnerDoor';
import { learnerPaths } from '@/learning/door/learnerPaths';
import { observerRoot } from './observerPaths';
import { watchedInVisit, type WatchedInVisit } from './watchedInVisit';

/**
 * The door of the operation observing a company: the trainings as its people are served them, of nobody in particular.
 * Everything can be tried, the videos, the games and the likes: what is done is kept in here, so that the pages go on as
 * they do for who takes the training, and none of it is sent. What people say under a video is only read. One door is one
 * visit: another starts with nothing done.
 */
export function createObserverDoor(): LearnerDoor {
  const watched = watchedInVisit();
  return {
    isParticipant: false,
    paths: learnerPaths(observerRoot),
    days: observedDays(watched),
    playback: observedPlayback(watched),
    games: observedGames(),
    likes: observedLikes(),
    comments: { list: listObservedComments, replies: listObservedReplies, writing: null },
  };
}

function observedDays(watched: WatchedInVisit): LearnerDays {
  const home = async () => {
    const served = await getObservedHome();
    const experiences = served.experiences.map(watched.over);
    const days = new Map(experiences.map(({ track }) => [track.id, track]));
    return { tracks: served.tracks.map(track => days.get(track.id) ?? track), experiences };
  };
  return {
    home,
    list: async () => (await home()).tracks,
    day: async trackId => watched.over(await getObservedDay(trackId)),
  };
}

function observedPlayback(watched: WatchedInVisit): LearnerPlayback {
  let opened = 0;
  return {
    // nothing is being counted: any part of the video, at any speed
    rules: { watchInOrder: false, fixedSpeed: false },
    prepare: () => undefined,
    open: async (trackId, lessonId) => ({ ...await getObservedVideo(trackId, lessonId), sessionId: `observer-${++opened}`, expiresAt: null }),
    saveRange: (_trackId, lesson, { positionMilliseconds, endMilliseconds }) =>
      Promise.resolve(watched.reach(lesson, positionMilliseconds, Math.max(positionMilliseconds, endMilliseconds))),
    savePosition: (_trackId, lesson, positionMilliseconds) => Promise.resolve(watched.reach(lesson, positionMilliseconds)),
    sendQuality: () => Promise.resolve(),
    // the files are the library's, by the video; a video without a picture shows the training's cover
    frameOf: () => null,
  };
}

function observedGames(): LearnerGames {
  const outcomes = new Map<string, GameOutcome>();
  return {
    list: async trackId => (await getObservedGames(trackId)).items.map(game => ({ ...game, outcome: outcomes.get(game.id) ?? null })),
    saveOutcome(_trackId, activityId, outcome) {
      // a game finished once is finished, however its window is closed the next time
      if (outcomes.get(activityId) !== 'completed') outcomes.set(activityId, outcome);
      return Promise.resolve();
    },
    saveReaction: () => Promise.resolve(),
  };
}

function observedLikes(): LearnerLikes {
  const mine = new Map<string, MyVideoReaction>();
  const like = (lessonId: string, comment: string | null) =>
    mine.set(lessonId, { lessonId, liked: true, comment, commentedAt: comment === null ? null : new Date().toISOString() });
  /** The likes of the company's people, and the observer's over them. */
  const of = async (trackId: string, lessonId: string): Promise<VideoLike> => {
    const theirs = await getObservedLike(trackId, lessonId);
    const own = mine.get(lessonId);
    return own ? { liked: true, count: theirs.count + 1, comment: own.comment } : theirs;
  };
  return {
    of,
    mine: () => Promise.resolve([...mine.values()]),
    save(trackId, lessonId, liked) {
      if (liked) like(lessonId, null); else mine.delete(lessonId);
      return of(trackId, lessonId);
    },
    saveFeedback(trackId, lessonId, text) {
      like(lessonId, text);
      return of(trackId, lessonId);
    },
  };
}
