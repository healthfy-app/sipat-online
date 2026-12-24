import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';
import { getLearningActivities, saveLearningActivityOutcome, saveLearningActivityReaction, type ActivityResult, type LearningActivity } from './api';
import DayActivities, { lessonDetails } from '@/learning/day/DayActivities';
import LearnerButton from '@/learning/LearnerButton';
import GamePlayer from '@/games/LazyGamePlayer';
import { Button } from '@/components/ui/button';
import type { GameOutcome, GameResult } from '@/games/gameKit';
import GameStage from '@/games/GameStage';
import { createCheckpointWatcher, watchCheckpoints, type Checkpoint } from '@sipat/video-player';
import { getErrorMessage } from '@/lib/errorMessage';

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
  const [activities, setActivities] = useState<LearningActivity[]>([]);
  const [active, setActive] = useState<LearningActivity | null>(null);
  const [error, setError] = useState('');
  const [saveError, setSaveError] = useState('');
  const [retry, setRetry] = useState(0);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [activitiesOpen, setActivitiesOpen] = useState(false);
  const resume = useRef(false);
  // where the page goes after the game on screen; null: back to the video
  const goingOn = useRef<(() => void) | null>(null);
  const opened = useRef(new Set<string>());
  const activeRef = useRef<LearningActivity | null>(null);
  const boundary = useRef<number | null>(null);
  // what the game on screen gave (the best try of the sitting) and whether the server already has it
  const played = useRef<{ id: string; result: ActivityResult; saved: Promise<boolean> } | null>(null);
  useEffect(() => {
    let current = true;
    setError(''); setActivities([]); setActivitiesOpen(false); opened.current.clear();
    getLearningActivities(trackId).then(result => { if (current) setActivities(result.items); })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar as atividades.')); });
    // the day is gone, and with it where its games lead
    return () => { current = false; goingOn.current = null; };
  }, [trackId, retry]);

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

  // only refs and setters: the same function for as long as the video element is the same
  const open = useCallback((activity: LearningActivity, shouldResume?: boolean, goOn?: () => void) => {
    if (activeRef.current) return;
    goingOn.current = goOn ?? null;
    // the game opens over the page, which a fullscreen player would hide
    if (document.fullscreenElement) void document.exitFullscreen?.().catch(() => undefined);
    resume.current = shouldResume ?? (!!videoRef.current && !videoRef.current.paused && !videoRef.current.ended);
    activeRef.current = activity;
    videoRef.current?.pause();
    opened.current.add(activity.id); setSaveError(''); setActive(activity);
  }, [videoRef]);

  function dismiss() {
    boundary.current = null; activeRef.current = null; goingOn.current = null; setActive(null);
  }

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
  useEffect(() => {
    const video = videoRef.current;
    if (!video || active) return;
    const atBoundary = (count: number, shouldResume: boolean) => {
      if (activeRef.current) return;
      const due = activities.find(item => !item.outcome && !opened.current.has(item.id) &&
        item.timeMilliseconds === null && item.afterVideoCount === count);
      if (due) { boundary.current = count; open(due, shouldResume); }
    };
    const onPlaying = () => atBoundary(boundaryBefore ?? lessonPosition - 1, true);
    const onEnded = () => atBoundary(lessonPosition, false);
    // activities at a moment of this video; none is due while another one is open
    const checkpoints = (): Checkpoint[] => activeRef.current ? [] : activities
      .filter(item => item.lessonId === lessonId && item.timeMilliseconds !== null)
      .map(item => ({ id: item.id, seconds: item.timeMilliseconds! / 1000, title: item.module.title,
        done: !!item.outcome || opened.current.has(item.id) }));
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
  }, [activities, lessonId, lessonPosition, boundaryBefore, active, playbackKey, videoRef, open]);

  // only a checkpoint (a moment of one video) names its lesson, so the server can refuse a list that went stale
  const send = (activity: LearningActivity, outcome: GameOutcome, result?: ActivityResult) => {
    const lesson = activity.lessonId && activity.timeMilliseconds !== null ? activity.lessonId : undefined;
    return saveLearningActivityOutcome(trackId, activity.id, outcome, { lessonId: lesson, result, gameId: activity.module.id });
  };

  // the game ended: its points go at once, so leaving the page on the result screen does not lose them
  function finished(activity: LearningActivity, best: GameResult) {
    const result: ActivityResult = { score: best.score, stars: best.stars, answers: best.answers };
    played.current = { id: activity.id, result, saved: send(activity, 'completed', result).then(() => true, () => false) };
  }

  async function close(requested: GameOutcome = 'skipped') {
    if (!active || busy) return;
    setBusy(true); setSaveError('');
    try {
      // a game that was finished is done, whichever way its window is closed; what already went is not sent again
      const done = played.current?.id === active.id ? played.current : null;
      const outcome: GameOutcome = done ? 'completed' : requested;
      if (!done || !(await done.saved)) await send(active, outcome, done?.result);
      played.current = null;
      setActivities(items => items.map(item => item.id === active.id
        ? { ...item, outcome: item.outcome === 'completed' ? 'completed' : outcome } : item));
      const next = boundary.current === null ? undefined : activities.find(item => !item.outcome &&
        !opened.current.has(item.id) && item.timeMilliseconds === null && item.afterVideoCount === boundary.current);
      if (next) {
        opened.current.add(next.id); activeRef.current = next; setActive(next);
        return;
      }
      const goOn = goingOn.current;
      dismiss();
      if (goOn) goOn();
      else if (resume.current && videoRef.current) {
        try { await videoRef.current.play(); }
        catch { setNotice('Atividade registrada. Use Reproduzir para continuar o vídeo.'); }
      }
    } catch (failure) {
      if ((failure as { code?: string } | null)?.code === 'learning.activity.stale') {
        // the list changed under this page: drop the game, show what the server said and read the list again
        dismiss();
        setNotice(getErrorMessage(failure, 'A lista de atividades mudou. Atualize a página.'));
        setRetry(value => value + 1);
        return;
      }
      setSaveError(getErrorMessage(failure, 'Não foi possível registrar a atividade. Tente novamente.'));
    } finally { setBusy(false); }
  }

  if (error) return <section className={lessonDetails} role="alert">
    <p>{error}</p><LearnerButton onClick={() => setRetry(value => value + 1)}>Recarregar atividades</LearnerButton>
  </section>;
  return <DayActivities
    activities={activities.map(item => ({ id: item.id, title: item.module.title, outcome: item.outcome }))}
    listOpen={activitiesOpen}
    notice={notice}
    onCloseList={closeActivityList}
    onOpenList={openActivityList}
    onStart={id => { const activity = activities.find(item => item.id === id); if (activity) startFromList(activity); }}
  >
    {active && <GameStage busy={busy} label={active.module.title} onClose={() => void close('skipped')}>
      <GamePlayer key={active.id} module={active.module} onClose={outcome => void close(outcome)}
        onFinished={best => finished(active, best)}
        onReact={liked => void saveLearningActivityReaction(trackId, active.id, liked, active.module.id).catch(() => undefined)} />
      {saveError && <div className="mt-2 flex flex-wrap items-center justify-between gap-2 rounded-xl bg-destructive-soft px-4 py-3 font-sans text-sm text-destructive" role="alert">
        <p className="m-0">{saveError}</p>
        <Button onClick={() => {
          dismiss();
          setNotice('A atividade não foi registrada. Use Reproduzir para continuar o vídeo.');
        }} size="sm" variant="outline">Fechar sem registrar</Button>
      </div>}
    </GameStage>}
  </DayActivities>;
}
