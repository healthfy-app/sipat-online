import { useCallback, useRef, useState, type Dispatch, type RefObject, type SetStateAction } from 'react';
import type { ActivityResult, LearningActivity } from '@/api';
import type { GameOutcome, GameResult } from '@/games/gameKit';
import { getErrorMessage } from '@/lib/errorMessage';
import { useLearnerDoor } from '../door/useLearnerDoor';
import { dueAtBoundary } from './activityRules';

/** The game open over the page: how it opens, what it sends and where the page goes once it is closed. */
export function useActivityGame({ trackId, videoRef, resume, opened, goingOn, activities, setActivities, setNotice, reload }: {
  trackId: string;
  videoRef: RefObject<HTMLVideoElement | null>;
  /** The video was playing when the page was covered: it goes on afterwards. */
  resume: RefObject<boolean>;
  opened: RefObject<Set<string>>;
  /** Where the page goes after the game on screen; null: back to the video. */
  goingOn: RefObject<(() => void) | null>;
  activities: LearningActivity[];
  setActivities: Dispatch<SetStateAction<LearningActivity[]>>;
  setNotice: (notice: string) => void;
  reload: () => void;
}) {
  const { games } = useLearnerDoor();
  const [active, setActive] = useState<LearningActivity | null>(null);
  const [saveError, setSaveError] = useState('');
  const [busy, setBusy] = useState(false);
  const activeRef = useRef<LearningActivity | null>(null);
  const boundary = useRef<number | null>(null);
  // what the game on screen gave (the best try of the sitting) and whether the server already has it
  const played = useRef<{ id: string; result: ActivityResult; saved: Promise<boolean> } | null>(null);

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
  }, [videoRef, resume, opened, goingOn]);

  function dismiss() {
    boundary.current = null; activeRef.current = null; goingOn.current = null; setActive(null);
  }

  // only a checkpoint (a moment of one video) names its lesson, so the server can refuse a list that went stale
  const send = (activity: LearningActivity, outcome: GameOutcome, result?: ActivityResult) => {
    const lesson = activity.lessonId && activity.timeMilliseconds !== null ? activity.lessonId : undefined;
    return games.saveOutcome(trackId, activity.id, outcome, { lessonId: lesson, result, gameId: activity.module.id });
  };

  // the game ended: its points go at once, so leaving the page on the result screen does not lose them
  function finished(activity: LearningActivity, best: GameResult) {
    const result: ActivityResult = { score: best.score, stars: best.stars, answers: best.answers };
    played.current = { id: activity.id, result, saved: send(activity, 'completed', result).then(() => true, () => false) };
  }

  // a game that was finished is done, whichever way its window is closed; what already went is not sent again
  async function record(activity: LearningActivity, requested: GameOutcome) {
    const done = played.current?.id === activity.id ? played.current : null;
    const outcome: GameOutcome = done ? 'completed' : requested;
    if (!done || !(await done.saved)) await send(activity, outcome, done?.result);
    played.current = null;
    setActivities(items => items.map(item => item.id === activity.id
      ? { ...item, outcome: item.outcome === 'completed' ? 'completed' : outcome } : item));
  }

  // the next game placed at the same boundary takes the screen; otherwise it is given back
  async function moveOn() {
    const next = boundary.current === null ? undefined : dueAtBoundary(activities, opened.current, boundary.current);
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
  }

  function refused(failure: unknown) {
    if ((failure as { code?: string } | null)?.code === 'learning.activity.stale') {
      // the list changed under this page: drop the game, show what the server said and read the list again
      dismiss();
      setNotice(getErrorMessage(failure, 'A lista de atividades mudou. Atualize a página.'));
      reload();
      return;
    }
    setSaveError(getErrorMessage(failure, 'Não foi possível registrar a atividade. Tente novamente.'));
  }

  async function close(requested: GameOutcome = 'skipped') {
    if (!active || busy) return;
    setBusy(true); setSaveError('');
    try {
      await record(active, requested);
      await moveOn();
    } catch (failure) {
      refused(failure);
    } finally { setBusy(false); }
  }

  function leaveUnsaved() {
    dismiss();
    setNotice('A atividade não foi registrada. Use Reproduzir para continuar o vídeo.');
  }

  return { active, activeRef, boundary, saveError, busy, open, finished, close, leaveUnsaved };
}
