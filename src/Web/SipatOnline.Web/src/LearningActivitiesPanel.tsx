import { useEffect, useRef, useState, type RefObject } from 'react';
import type { LearningActivity } from './api';
import DayActivities, { lessonDetails } from '@/learning/day/DayActivities';
import { ActivityGame } from '@/learning/day/ActivityGame';
import { useActivityGame } from '@/learning/day/useActivityGame';
import { useCheckpoints } from '@/learning/day/useCheckpoints';
import { useDayActivityList } from '@/learning/day/useDayActivityList';
import LearnerButton from '@/learning/LearnerButton';

export default function LearningActivitiesPanel({ trackId, lessonId, lessonPosition, boundaryBefore, playbackKey, videoRef, onActivities, startRef, onPlayingGame }: {
  trackId: string; lessonId: string | null; playbackKey: string | undefined;
  lessonPosition: number;
  /** Position of the house video before this one (0 if none): extras in between are skipped. Defaults to `lessonPosition - 1`. */
  boundaryBefore?: number;
  videoRef: RefObject<HTMLVideoElement | null>;
  /** Lets the page draw the activities on the video timeline. */
  onActivities?: (activities: LearningActivity[]) => void;
  /** Told which game opened over the page, and null when the last one closes, so nothing else moves on meanwhile. */
  onPlayingGame?: (activityId: string | null) => void;
  /**
   * Receives the way to start a game by its id, for who lists the games elsewhere on the page. With `goOn`, the game
   * once played or skipped leads there instead of back to the video.
   */
  startRef?: RefObject<((activityId: string, goOn?: () => void) => void) | null>;
}) {
  const [notice, setNotice] = useState('');
  const [activitiesOpen, setActivitiesOpen] = useState(false);
  const resume = useRef(false);
  const goingOn = useRef<(() => void) | null>(null);
  const opened = useRef(new Set<string>());
  const { activities, setActivities, error, reload } = useDayActivityList({ trackId, opened, goingOn, setActivitiesOpen });
  const { active, activeRef, boundary, saveError, busy, open, finished, close, leaveUnsaved } = useActivityGame({
    trackId, videoRef, resume, opened, goingOn, activities, setActivities, setNotice, reload,
  });

  useEffect(() => { onActivities?.(activities); }, [activities, onActivities]);
  useEffect(() => { onPlayingGame?.(active?.id ?? null); }, [active, onPlayingGame]);
  useEffect(() => {
    if (!startRef) return;
    startRef.current = (id, goOn) => {
      const activity = activities.find(item => item.id === id);
      if (activity) open(activity, goOn ? false : undefined, goOn);
    };
    return () => { startRef.current = null; };
  });
  useCheckpoints({ activities, active, lessonId, lessonPosition, boundaryBefore, playbackKey, videoRef, open, activeRef, opened, boundary });

  function openActivityList() {
    resume.current = !!videoRef.current && !videoRef.current.paused && !videoRef.current.ended;
    videoRef.current?.pause();
    setActivitiesOpen(true);
  }

  function closeActivityList() {
    setActivitiesOpen(false);
    const shouldResume = resume.current;
    resume.current = false;
    if (shouldResume && videoRef.current) {
      void videoRef.current.play().catch(() => {
        setNotice('Use Reproduzir para continuar o vídeo.');
      });
    }
  }

  function startFromList(activity: LearningActivity) {
    const shouldResume = resume.current;
    setActivitiesOpen(false);
    open(activity, shouldResume);
  }

  if (error) return <section className={lessonDetails} role="alert">
    <p>{error}</p><LearnerButton onClick={reload}>Recarregar atividades</LearnerButton>
  </section>;
  return <DayActivities
    activities={activities.map(item => ({ id: item.id, title: item.module.title, outcome: item.outcome }))}
    listOpen={activitiesOpen}
    notice={notice}
    onCloseList={closeActivityList}
    onOpenList={openActivityList}
    onStart={id => { const activity = activities.find(item => item.id === id); if (activity) startFromList(activity); }}
  >
    {active && <ActivityGame activity={active} busy={busy} onClose={outcome => void close(outcome)} onFinished={best => finished(active, best)}
      onLeaveUnsaved={leaveUnsaved} saveError={saveError} trackId={trackId} />}
  </DayActivities>;
}
