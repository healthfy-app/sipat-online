import { useEffect, type RefObject } from 'react';
import type { LearningActivity } from '@/api';
import { createCheckpointWatcher, watchCheckpoints, type Checkpoint } from '@sipat/video-player';
import { checkpointsOf, dueAtBoundary } from './activityRules';

/** Opens each game when the video reaches its place: at a moment of the video, or between two videos of the day. */
export function useCheckpoints({ activities, active, lessonId, lessonPosition, boundaryBefore, playbackKey, videoRef, open, activeRef, opened, boundary }: {
  activities: LearningActivity[];
  active: LearningActivity | null;
  lessonId: string | null;
  lessonPosition: number;
  boundaryBefore: number | undefined;
  /** Changes when the player on screen is another one. */
  playbackKey: string | undefined;
  videoRef: RefObject<HTMLVideoElement | null>;
  open: (activity: LearningActivity, shouldResume?: boolean) => void;
  activeRef: RefObject<LearningActivity | null>;
  opened: RefObject<Set<string>>;
  boundary: RefObject<number | null>;
}) {
  useEffect(() => {
    const video = videoRef.current;
    if (!video || active) return;
    const atBoundary = (count: number, shouldResume: boolean) => {
      if (activeRef.current) return;
      const due = dueAtBoundary(activities, opened.current, count);
      if (due) { boundary.current = count; open(due, shouldResume); }
    };
    const onPlaying = () => atBoundary(boundaryBefore ?? lessonPosition - 1, true);
    const onEnded = () => atBoundary(lessonPosition, false);
    // none is due while another one is open
    const checkpoints = (): Checkpoint[] => activeRef.current ? [] : checkpointsOf(activities, lessonId, opened.current);
    const onDue = (checkpoint: Checkpoint) => {
      const due = activities.find(item => item.id === checkpoint.id);
      if (due) open(due);
    };
    const watcher = createCheckpointWatcher({ reopenOnRewind: false });
    const stopWatching = watchCheckpoints(video, { checkpoints, reopenOnRewind: false, onDue }, watcher);
    video.addEventListener('playing', onPlaying);
    video.addEventListener('ended', onEnded);
    if (!video.paused) {
      onPlaying();
      const due = watcher.due(checkpoints(), video.currentTime, true, video.seeking);
      if (due) { watcher.fire(due.id); onDue(due); }
    }
    return () => {
      stopWatching();
      video.removeEventListener('playing', onPlaying);
      video.removeEventListener('ended', onEnded);
    };
  }, [activities, lessonId, lessonPosition, boundaryBefore, active, playbackKey, videoRef, open, activeRef, opened, boundary]);
}
