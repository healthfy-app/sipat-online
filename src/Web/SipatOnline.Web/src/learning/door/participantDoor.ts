import {
  getAssignedLearningTrack, getLearningActivities, getLearningHome, getVideoLike, likeVideoComment, listAssignedLearningTracks,
  listMyVideoReactions, listVideoCommentReplies, listVideoComments, primeAntiforgeryToken, recordLearningPlaybackRange, removeVideoComment,
  reportVideoComment, saveLearningActivityOutcome, saveLearningActivityReaction, saveLearningPosition, saveVideoLike, saveVideoLikeComment,
  sendPlaybackQuality, sendVideoComment, startLearningPlayback,
} from '@/api';
import { lessonMediaUrl } from '@/api/learningMedia';
import type { LearnerDoor } from './learnerDoor';
import { learnerPaths } from './learnerPaths';

/** The door of who takes the trainings: the server answers with what is theirs, and keeps what they do. */
export const participantDoor: LearnerDoor = {
  isParticipant: true,
  paths: learnerPaths('/learning'),
  days: {
    home: () => getLearningHome(),
    list: () => listAssignedLearningTracks(),
    day: trackId => getAssignedLearningTrack(trackId),
  },
  playback: {
    // what counts is what was watched: nothing is skipped, and nothing goes by faster
    rules: { watchInOrder: true, fixedSpeed: true },
    prepare: () => { void primeAntiforgeryToken(); },
    open: (trackId, lessonId) => startLearningPlayback(trackId, lessonId),
    saveRange: (trackId, lesson, range) => recordLearningPlaybackRange(trackId, lesson.id, range),
    savePosition: (trackId, lesson, position) => saveLearningPosition(trackId, lesson.id, position),
    sendQuality: (trackId, summary) => sendPlaybackQuality(trackId, summary),
    frameOf: lessonMediaUrl,
  },
  games: {
    list: trackId => getLearningActivities(trackId).then(found => found.items),
    saveOutcome: (trackId, activityId, outcome, played) => saveLearningActivityOutcome(trackId, activityId, outcome, played),
    saveReaction: (trackId, activityId, liked, gameId) => saveLearningActivityReaction(trackId, activityId, liked, gameId),
  },
  likes: {
    mine: () => listMyVideoReactions(),
    of: (trackId, lessonId) => getVideoLike(trackId, lessonId),
    save: (trackId, lessonId, liked) => saveVideoLike(trackId, lessonId, liked),
    saveFeedback: (trackId, lessonId, text) => saveVideoLikeComment(trackId, lessonId, text),
  },
  comments: {
    list: (...asked) => listVideoComments(...asked),
    replies: (...asked) => listVideoCommentReplies(...asked),
    writing: {
      send: (...written) => sendVideoComment(...written),
      remove: commentId => removeVideoComment(commentId),
      report: (commentId, category) => reportVideoComment(commentId, category),
      like: (commentId, liked) => likeVideoComment(commentId, liked),
    },
  },
};
