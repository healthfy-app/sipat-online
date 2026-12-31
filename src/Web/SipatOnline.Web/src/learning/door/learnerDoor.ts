import type {
  LearningActivity, LearningExperience, LearningHome, LearningLessonProgress, LearningPlaybackSession, LearningProgress, LearningTrackCard,
  MyVideoReaction, PlaybackQualitySummary, PlaybackRange, PlayedActivity, VideoComment, VideoCommentPage, VideoLike,
} from '@/api';
import type { GameOutcome } from '@/games/gameKit';
import type { PlayerRules } from '@sipat/video-player';
import type { LearnerPaths } from './learnerPaths';

/** The days of the trainings: all of them with their videos, the list alone, and one of them. */
export interface LearnerDays {
  home: () => Promise<LearningHome>;
  list: () => Promise<LearningTrackCard[]>;
  day: (trackId: string) => Promise<LearningExperience>;
}

/** A video ready to play. `expiresAt`: null when it serves for as long as the page is open. */
export type VideoSession = Omit<LearningPlaybackSession, 'expiresAt'> & { expiresAt: string | null };

/** The videos: how one is gone through, where its files are and what becomes of what was watched. */
export interface LearnerPlayback {
  rules: PlayerRules;
  /** A day is being opened: what its first save needs is asked meanwhile, so it does not stand between the tap and the video. */
  prepare: () => void;
  open: (trackId: string, lessonId: string) => Promise<VideoSession>;
  saveRange: (trackId: string, lesson: LearningLessonProgress, range: PlaybackRange) => Promise<LearningProgress>;
  savePosition: (trackId: string, lesson: LearningLessonProgress, positionMilliseconds: number) => Promise<LearningProgress>;
  sendQuality: (trackId: string, summary: PlaybackQualitySummary) => Promise<void>;
  /** The file a frame of the video can be shown from; null when there is none to reach by its lesson. */
  frameOf: (lessonId: string) => string | null;
}

/** The games of the days, and what becomes of having played them. */
export interface LearnerGames {
  list: (trackId: string) => Promise<LearningActivity[]>;
  saveOutcome: (trackId: string, activityId: string, outcome: GameOutcome, played: PlayedActivity) => Promise<unknown>;
  saveReaction: (trackId: string, activityId: string, liked: boolean | null, gameId: string) => Promise<unknown>;
}

/** The likes of the videos, and the feedback that goes with one. */
export interface LearnerLikes {
  /** The videos the person liked. */
  mine: () => Promise<MyVideoReaction[]>;
  of: (trackId: string, lessonId: string) => Promise<VideoLike>;
  save: (trackId: string, lessonId: string, liked: boolean) => Promise<VideoLike>;
  saveFeedback: (trackId: string, lessonId: string, text: string) => Promise<VideoLike>;
}

/** What can be said, and done to what was said, under a video. */
export interface CommentWriting {
  send: (trackId: string, lessonId: string, text: string, parentId?: number) => Promise<VideoComment>;
  remove: (commentId: number) => Promise<unknown>;
  report: (commentId: number, category: string) => Promise<unknown>;
  like: (commentId: number, liked: boolean) => Promise<{ liked: boolean; likes: number }>;
}

/** The comments under the videos. `writing`: null for who only reads them. */
interface LearnerComments {
  list: (trackId: string, lessonId: string, before?: number) => Promise<VideoCommentPage>;
  replies: (commentId: number, after?: number) => Promise<VideoComment[]>;
  writing: CommentWriting | null;
}

/**
 * What the pages of the trainings stand on: where they live, where what they show comes from and what becomes of what is
 * done in them. The pages are the same for whoever opens them; who they are changes only the door.
 */
export interface LearnerDoor {
  paths: LearnerPaths;
  days: LearnerDays;
  playback: LearnerPlayback;
  games: LearnerGames;
  likes: LearnerLikes;
  comments: LearnerComments;
  /** Someone of the company, who has a place in its ranking, enters its draws and is given certificates. */
  isParticipant: boolean;
}
