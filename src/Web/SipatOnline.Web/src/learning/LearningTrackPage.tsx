import { ArrowLeft, ArrowRight } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import LearningActivitiesPanel from '@/LearningActivitiesPanel';
import {
  listAssignedLearningTracks,
  recordLearningPlaybackRange,
  sendPlaybackQuality,
  saveLearningPosition,
  startLearningPlayback,
  type LearningActivity,
  type LearningExperience,
  type LearningLessonProgress,
  type LearningPlaybackSession,
  type LearningProgress,
  type LearningTrackCard,
} from '@/api';
import {
  getTrackDisplayTitle,
  getTrackPath,
  getNextLesson,
  houseLessons,
  isClosed,
  opensLine,
  getLearningErrorMessage,
  type LearningSummary,
} from './learningHelpers';
import { getTrainingPath, groupTrainings } from './trainings';
import LoadingState from '@/LoadingState';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import {
  ExternalVideoLink,
  ExternalVideoPlayer,
  SipatVideoPlayer,
  type PlayerEvent,
  type PlayerQualitySummary,
  type SaveReason,
  type SipatVideoPlayerHandle,
  type WatchedRange,
} from '@sipat/video-player';
import VideoComments from '@/comments/VideoComments';
import VideoLikeButton from '@/comments/VideoLikeButton';
import { opensWhen } from '@/trainings/dayOpening';
import { partWord } from '@/trainings/partWord';
import { formatDayDate } from './WeekVideos';
import UpNextCard from './UpNextCard';
import { useDayOpening } from './useDayOpening';
import { forgetLearningHome } from './useLearningHome';
import { forgetRankingStanding } from '@/ranking/RankingBadge';
import { askedLesson, loadDay } from './day/loadDay';
import { DayFinish } from './day/DayFinish';
import { DayAbout, DayClosed, DayControls, DayPlaylist, DayStageHead, DayTop } from './day/DayParts';
import { dayPlace, dayStanding, daySteps, isExternalLesson } from './day/dayLessons';
import './LearningMotion.css';

export default function LearningTrackPage({
  participantId,
  resumeLessonId,
  setSummary,
  trackId,
}: {
  /** Who is signed in: the list of days the trainings' pages read a moment ago is theirs. */
  participantId?: string;
  resumeLessonId: string | null;
  setSummary?: (summary: LearningSummary | null) => void;
  trackId: string;
}) {
  const navigate = useNavigate();
  const [assignedTracks, setAssignedTracks] = useState<LearningTrackCard[]>([]);
  const [experience, setExperience] = useState<LearningExperience | null>(null);
  const [apiTrackId, setApiTrackId] = useState<string | null>(null);
  const [selectedLessonId, setSelectedLessonId] = useState<string | null>(null);
  const [query] = useSearchParams();
  const askedVideoId = query.get('video');
  // what the address asks for (?video=, or ?lesson= to resume): read when the day arrives, and followed while on it
  const asked = useRef({ video: askedVideoId, lesson: resumeLessonId });
  asked.current = { video: askedVideoId, lesson: resumeLessonId };
  // arrived by a button that plays, or the day went on by itself: the video that comes to the stage starts, once
  const { state: arrival } = useLocation();
  const playAsked = useRef(!!(arrival as { play?: boolean } | null)?.play);
  // the session remembers its lesson, so a player never mounts with one lesson's session under another lesson
  const [playbackSession, setPlaybackSession] = useState<(LearningPlaybackSession & { lessonId: string }) | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isStartingPlayback, setIsStartingPlayback] = useState(false);
  const [error, setError] = useState('');
  const [playbackError, setPlaybackError] = useState('');
  const [saveMessage, setSaveMessage] = useState('');
  const [retry, setRetry] = useState(0);
  const [playbackRetry, setPlaybackRetry] = useState(0);
  const [isPlaying, setIsPlaying] = useState(false);
  const [activities, setActivities] = useState<LearningActivity[]>([]);
  const startActivity = useRef<((activityId: string, goOn?: () => void) => void) | null>(null);
  // a game is open over the page: the next video waits for it to close before its countdown starts
  const [playingGame, setPlayingGame] = useState(false);
  // the games opened since the video came to the stage, in whatever way: "Próximo" goes on from them
  const [openedGames, setOpenedGames] = useState<readonly string[]>([]);
  const handlePlayingGame = useCallback((activityId: string | null) => {
    setPlayingGame(activityId !== null);
    if (activityId) setOpenedGames(known => [...known, activityId]);
  }, []);
  // the day "Próximo" is leading to, until it opens there the games placed before the first video
  const startingDay = useRef<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const videoRef = useRef<HTMLVideoElement>(null);
  const playerRef = useRef<SipatVideoPlayerHandle>(null);
  const lastSavePositionRef = useRef(0);
  const saveInFlightRef = useRef(false);
  const pendingSaveRef = useRef<Promise<boolean> | null>(null);
  const playbackIdentityRef = useRef('');
  const advanceAfterCompletionRef = useRef(false);
  // what the save of the end of the video did: the 'ended' event that follows only advances when neither happened
  const endedSaveRef = useRef<'failed' | 'moved' | null>(null);
  const switchingLessonRef = useRef(false);
  const [switchingLesson, setSwitchingLesson] = useState(false);
  /** The video on stage ended: what comes next in the list of the day, a video or a game, starts by itself after a countdown. */
  const [goingOn, setGoingOn] = useState(false);
  useEffect(() => { setGoingOn(false); setOpenedGames([]); setIsPlaying(false); }, [selectedLessonId]);
  // who is writing a comment is not taken to the next video: the countdown stops, and does not start
  const commentDrafts = useRef(new Map<string, string>());
  const writingComment = useRef(false);
  // two places to write: the comments under the video and the small box that comes after a like
  const writingIn = useRef({ comments: false, likeBox: false });
  const writingAt = useCallback((place: 'comments' | 'likeBox', writing: boolean) => {
    writingIn.current[place] = writing;
    writingComment.current = writingIn.current.comments || writingIn.current.likeBox;
    if (writing) setGoingOn(false);
  }, []);
  const handleWriting = useCallback((writing: boolean) => writingAt('comments', writing), [writingAt]);
  const handleLikeBoxWriting = useCallback((writing: boolean) => writingAt('likeBox', writing), [writingAt]);
  const [saveFailed, setSaveFailed] = useState(false);
  // a way out (a link, another video) whose save failed: the person is told the part not saved will not count, and decides
  const [unsavedExit, setUnsavedExit] = useState<(() => void) | null>(null);

  useEffect(() => {
    let active = true;
    setIsLoading(true);
    setError('');
    setExperience(null);
    setApiTrackId(null);
    setAssignedTracks([]);
    setActivities([]);
    setSelectedLessonId(null);

    loadDay(trackId, participantId)
      .then(({ tracks, trackId: resolvedTrackId, day: data }) => {
        if (active) {
          setAssignedTracks(tracks);
          setApiTrackId(resolvedTrackId);
          setExperience(data);
          setSelectedLessonId(askedLesson(data.lessons, asked.current)?.id ?? getNextLesson(data.lessons)?.id ?? null);
        }
      })
      .catch((loadError: unknown) => { if (active) setError(getLearningErrorMessage(loadError)); })
      .finally(() => { if (active) setIsLoading(false); });

    return () => {
      active = false;
    };
  }, [trackId, participantId, retry]);

  // a day that opens while the page is there: the one on it comes with its videos, and the next one can be gone to
  useDayOpening(assignedTracks, () => {
    if (experience && isClosed(experience.track)) setRetry(value => value + 1);
    else listAssignedLearningTracks().then(setAssignedTracks, () => undefined);
  });

  // another video of the same day asked by the address: it comes to the stage as a tap on the list brings it (what was
  // watched is saved first), and the day is not loaded again
  useEffect(() => {
    const lesson = experienceRef.current && askedLesson(experienceRef.current.lessons, asked.current);
    if (lesson) void selectLesson(lesson);
  }, [askedVideoId, resumeLessonId]);

  const selectedLesson = useMemo(
    () => experience?.lessons.find((lesson) => lesson.id === selectedLessonId) ?? null,
    [experience, selectedLessonId],
  );
  const experienceRef = useRef(experience);
  const selectedLessonRef = useRef(selectedLesson);
  const completedLessonIdsRef = useRef(new Set<string>());
  experienceRef.current = experience;
  selectedLessonRef.current = selectedLesson;
  const activeSession = playbackSession && playbackSession.lessonId === selectedLesson?.id ? playbackSession : null;
  playbackIdentityRef.current = `${apiTrackId}/${selectedLessonId}/${activeSession?.sessionId}`;

  const journeyTracks = useMemo(
    () => experience
      ? assignedTracks.map((track) => track.id === experience.track.id
        ? {
            ...track,
            completedLessonCount: experience.track.completedLessonCount,
            progressPercentage: experience.track.progressPercentage,
          }
        : track)
      : assignedTracks,
    [assignedTracks, experience],
  );
  // the training this day belongs to: what the side bar counts, and where the way back leads
  const trainings = useMemo(() => groupTrainings(journeyTracks), [journeyTracks]);
  const trainingId = experience?.track.sipatEventId;
  const training = useMemo(() => trainings.find(item => item.id === trainingId), [trainings, trainingId]);
  const trainingPath = training ? getTrainingPath(training, trainings) : '/learning';

  useEffect(() => {
    if (!setSummary) {
      return;
    }
    setSummary(training
      ? { percentage: training.percentage, completed: training.partsDone, total: training.parts, word: training.word }
      : null);
  }, [setSummary, training]);

  // leaving the day: the progress moved here, so the pages of the trainings ask for the home (and the ranking) again
  useEffect(() => () => { setSummary?.(null); forgetLearningHome(); forgetRankingStanding(); }, [setSummary]);

  useEffect(() => {
    // an extra plays in the provider's player: no session, no resume, nothing to save
    if (!selectedLesson || !apiTrackId || selectedLesson.isBonus) {
      setPlaybackSession(null);
      setPlaybackError('');
      setIsStartingPlayback(false);
      setSaveMessage('');
      return;
    }

    let active = true;
    setIsStartingPlayback(true);
    setPlaybackSession(null);
    setPlaybackError('');
    setSaveMessage('');
    lastSavePositionRef.current = selectedLesson.lastPlaybackPositionMilliseconds;
    endedSaveRef.current = null;

    const lessonId = selectedLesson.id;
    startLearningPlayback(apiTrackId, lessonId)
      .then((session) => {
        if (active) {
          setPlaybackSession({ ...session, lessonId });
        }
      })
      .catch((playbackErrorValue: unknown) => {
        if (active) {
          setPlaybackError(getLearningErrorMessage(playbackErrorValue));
        }
      })
      .finally(() => {
        if (active) {
          setIsStartingPlayback(false);
        }
      });

    return () => {
      active = false;
    };
  }, [apiTrackId, selectedLesson?.id, playbackRetry]);

  const applyProgress = useCallback((progress: LearningProgress) => {
    if (progress.isCompleted) {
      completedLessonIdsRef.current.add(progress.lessonId);
    }
    setExperience((current) => {
      if (!current) {
        return current;
      }

      const lessons = current.lessons.map((lesson) =>
        lesson.id === progress.lessonId
          ? {
              ...lesson,
              lastPlaybackPositionMilliseconds: progress.lastPlaybackPositionMilliseconds,
              watchedPercentage: progress.watchedPercentage,
              isCompleted: progress.isCompleted,
              completedAt: progress.completedAt,
            }
          : lesson,
      );
      // an extra never counts: only the house videos make the numbers of the day
      const counted = houseLessons(lessons);
      const completedLessonCount = counted.filter((lesson) => lesson.isCompleted).length;
      const totalDuration = counted.reduce((total, lesson) => total + lesson.durationMilliseconds, 0);
      const watchedDuration = counted.reduce(
        (total, lesson) => total + lesson.durationMilliseconds * lesson.watchedPercentage / 100,
        0,
      );

      return {
        ...current,
        lessons,
        track: {
          ...current.track,
          completedLessonCount,
          progressPercentage: counted.length > 0 && completedLessonCount === counted.length
            ? 100
            : totalDuration === 0 ? 0 : Math.min(99, Math.floor(watchedDuration * 100 / totalDuration)),
        },
      };
    });
  }, []);

  /** Sends one save the player asked for. One at a time; the range is clamped to the lesson's duration. */
  const savePlayback = useCallback(async function save(
    reason: SaveReason, positionMs: number, range: WatchedRange | null,
  ): Promise<boolean> {
    const lesson = selectedLesson;
    const session = activeSession;
    const assignedTrackId = apiTrackId;
    if (!lesson || !session || !assignedTrackId) {
      return true;
    }
    const identity = `${assignedTrackId}/${lesson.id}/${session.sessionId}`;
    while (pendingSaveRef.current) {
      await pendingSaveRef.current;
    }
    if (playbackIdentityRef.current !== identity) return true;

    const clamp = (value: number) => Math.min(lesson.durationMilliseconds, Math.max(0, value));
    const positionMilliseconds = clamp(positionMs);
    const rangeStart = range === null ? null : clamp(range.startMs);
    // a provider video that ended was watched to its end, even when the length typed in the editor was a bit longer
    const rangeEnd = range === null ? null
      : reason === 'ended' && isExternalLesson(lesson) ? lesson.durationMilliseconds : clamp(range.endMs);
    // a range that clamping leaves under 1 ms is saved as a position only
    const hasRange = rangeStart !== null && rangeEnd !== null && rangeEnd - rangeStart >= 1;
    if (!hasRange && Math.abs(positionMilliseconds - lastSavePositionRef.current) < 1) {
      return true;
    }

    if (reason === 'ended') {
      advanceAfterCompletionRef.current = true;
      endedSaveRef.current = null;
    }
    saveInFlightRef.current = true;
    setIsSaving(true);
    const work = (async () => { try {
      const progress = hasRange
        ? await recordLearningPlaybackRange(
          assignedTrackId,
          lesson.id,
          session.sessionId,
          rangeStart,
          rangeEnd,
          positionMilliseconds,
        )
        : await saveLearningPosition(assignedTrackId, lesson.id, positionMilliseconds);
      applyProgress(progress);
      advanceToNextLessonIfCompleted(progress);
      // a save that worked says nothing: the bar of the video in the list is what moves
      if (playbackIdentityRef.current === identity) {
        lastSavePositionRef.current = positionMilliseconds;
        setSaveMessage('');
        setSaveFailed(false);
      }
      return true;
    } catch (saveError) {
      if (reason === 'ended') {
        advanceAfterCompletionRef.current = false;
        endedSaveRef.current = 'failed';
      }
      setSaveMessage(getLearningErrorMessage(saveError));
      setSaveFailed(true);
      return false;
    } })();
    pendingSaveRef.current = work;
    try { return await work; } finally {
      if (pendingSaveRef.current === work) pendingSaveRef.current = null;
      saveInFlightRef.current = false;
      setIsSaving(false);
    }
  }, [activeSession, apiTrackId, applyProgress, selectedLesson]);

  const activeSessionId = activeSession?.sessionId;
  useEffect(() => {
    const video = videoRef.current;
    if (!activeSessionId || !video || !playAsked.current) return;
    // after the player put the video where the person stopped; a browser that refuses leaves it ready to be played
    const start = () => { playAsked.current = false; playerRef.current?.play().catch(() => undefined); };
    if (video.readyState >= 1) { start(); return; }
    video.addEventListener('loadedmetadata', start, { once: true });
    return () => video.removeEventListener('loadedmetadata', start);
  }, [activeSessionId]);

  /** Leaves the day for another page once what was watched is saved; when it is not, the person is warned and decides. */
  const leaveTo = useCallback((path: string, day: string | null = null) => {
    if (switchingLessonRef.current) return;
    switchingLessonRef.current = true; setSwitchingLesson(true);
    const player = playerRef.current;
    player?.pause();
    const go = () => { startingDay.current = day; navigate(path); };
    // the player sends the quality report first, then the last range
    void (player?.requestSave('leave') ?? Promise.resolve(true)).then(saved => {
      if (saved) go(); else setUnsavedExit(() => go);
    }).finally(() => { switchingLessonRef.current = false; setSwitchingLesson(false); });
  }, [navigate]);

  /** The warning's "Tentar de novo": the way out it held is taken once the save works. */
  async function retryUnsavedExit() {
    const go = unsavedExit;
    if (!go) return;
    if (await (playerRef.current?.requestSave('pause') ?? Promise.resolve(true))) { setUnsavedExit(null); go(); }
  }

  useEffect(() => {
    if (!experience || !selectedLesson || !activities.length || startingDay.current !== experience.track.id) return;
    startingDay.current = null;
    // who is already past the first video has those games behind
    if (experience.lessons.some(lesson => !lesson.isBonus && lesson.position < selectedLesson.position)) return;
    const open = ([first, ...rest]: LearningActivity[]) => { if (first) startActivity.current?.(first.id, () => open(rest)); };
    open(activities.filter(item => item.timeMilliseconds === null && item.afterVideoCount === 0));
  }, [activities, experience, selectedLesson]);

  useEffect(() => {
    function leave(event: MouseEvent) {
      if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
      const link = event.target instanceof Element ? event.target.closest<HTMLAnchorElement>('a[href]') : null;
      if (!link || link.target || link.hasAttribute('download') || !videoRef.current) return;
      const destination = new URL(link.href, window.location.href);
      if (destination.origin !== window.location.origin || destination.pathname === window.location.pathname) return;
      event.preventDefault();
      leaveTo(`${destination.pathname}${destination.search}${destination.hash}`);
    }
    function beforeUnload(event: BeforeUnloadEvent) {
      if (!videoRef.current || (videoRef.current.paused && !saveInFlightRef.current && !saveFailed)) return;
      event.preventDefault(); event.returnValue = '';
    }
    document.addEventListener('click', leave, true);
    window.addEventListener('beforeunload', beforeUnload);
    return () => {
      document.removeEventListener('click', leave, true);
      window.removeEventListener('beforeunload', beforeUnload);
    };
  }, [leaveTo, saveFailed]);

  function sendQuality(summary: PlayerQualitySummary) {
    const lessonId = selectedLesson?.id;
    const sessionId = activeSession?.sessionId;
    if (!apiTrackId || !lessonId || !sessionId) return;
    // the measurement never disturbs the video: a failed report is dropped
    try {
      void Promise.resolve(sendPlaybackQuality(apiTrackId, { ...summary, lessonId, playbackSessionId: sessionId }))
        .catch(() => undefined);
    } catch {
      // ignore
    }
  }

  function handlePlayerEvent(event: PlayerEvent): void | Promise<boolean> {
    switch (event.type) {
      case 'save':
        return savePlayback(event.reason, event.positionMs, event.range);
      case 'playing':
        setIsPlaying(true);
        // watching the finished video again cancels the countdown
        setGoingOn(false);
        if (activeSession?.expiresAt && Date.parse(activeSession.expiresAt) <= Date.now()) {
          playerRef.current?.pause();
          setPlaybackError('Sua sessão de vídeo expirou. Inicie uma nova sessão para continuar.');
          setPlaybackSession(null);
        }
        return;
      case 'paused':
        setIsPlaying(false);
        return;
      case 'ended':
        setIsPlaying(false);
        handleVideoEnded();
        return;
      case 'seekBlocked':
        // the player itself says so over the video (seen in full screen too)
        return;
      case 'error':
        setPlaybackSession(null);
        setPlaybackError('Não foi possível carregar o vídeo. Verifique sua conexão e tente novamente.');
        return;
      case 'quality':
        sendQuality(event.summary);
        return;
    }
  }

  async function selectLesson(lesson: LearningLessonProgress) {
    if (switchingLessonRef.current) {
      return;
    }
    if (lesson.id === selectedLessonId) {
      // back at the video on stage, from a game after it
      setOpenedGames([]);
      return;
    }
    switchingLessonRef.current = true; setSwitchingLesson(true);
    const player = playerRef.current;
    player?.pause();
    try {
      if (await (player?.requestSave('pause') ?? Promise.resolve(true))) setSelectedLessonId(lesson.id);
      else setUnsavedExit(() => () => setSelectedLessonId(lesson.id));
    } finally { switchingLessonRef.current = false; setSwitchingLesson(false); }
  }

  function advanceToNextLessonIfCompleted(progress: LearningProgress) {
    if (!progress.isCompleted || !advanceAfterCompletionRef.current || !selectedLesson) {
      return;
    }
    advanceAfterCompletionRef.current = false;
    endedSaveRef.current = 'moved';
    goOnAfter(selectedLesson.id);
  }

  /** The video ended and counts: the day goes on by itself, unless the person is writing or already left this video. */
  function goOnAfter(lessonId: string) {
    // not at once: a countdown over the finished video, then what comes next in the list starts by itself
    if (selectedLessonRef.current?.id === lessonId && !writingComment.current) setGoingOn(true);
  }

  /** The player saved the end of the video before this: advance only if that save worked and did not advance already. */
  function handleVideoEnded() {
    const endedLessonId = selectedLesson?.id;
    const outcome = endedSaveRef.current;
    endedSaveRef.current = null;
    advanceAfterCompletionRef.current = false;
    if (!endedLessonId || outcome !== null) {
      return;
    }
    if (completedLessonIdsRef.current.has(endedLessonId) ||
      (selectedLessonRef.current?.id === endedLessonId && selectedLessonRef.current.isCompleted)) {
      goOnAfter(endedLessonId);
    }
  }

  if (isLoading) {
    return <LoadingState className="learning-state">Carregando o dia...</LoadingState>;
  }

  if (error || !experience) {
    return (
      <main className="learning-page">
        <Link className="learning-back-to-courses" to="/learning">← Meus treinamentos</Link>
        <div className="learning-state learning-error" role="alert">
          <p>{error || 'Não foi possível carregar este dia.'}</p>
          <div className="learning-state-actions">
            <button className="button button-secondary" onClick={() => setRetry((value) => value + 1)} type="button">
              Tentar novamente
            </button>
            <Link className="button button-quiet" to="/learning">Voltar aos treinamentos</Link>
          </div>
        </div>
      </main>
    );
  }

  const currentIndex = experience.lessons.findIndex((lesson) => lesson.id === selectedLesson?.id);
  const previousLesson = currentIndex > 0 ? experience.lessons[currentIndex - 1] : null;
  const standing = dayStanding(experience.lessons);
  // the house video before the one on stage: a game placed there opens when this one starts
  const boundaryBefore = standing.hasExtras && selectedLesson && !selectedLesson.isBonus
    ? standing.counted.filter(item => item.position < selectedLesson.position).at(-1)?.position ?? 0
    : undefined;
  const trackTitle = getTrackDisplayTitle(experience.track.title);
  const dayTitle = experience.track.dayTitle ?? null;
  const dayPosition = experience.track.dayPosition ?? null;
  // "Dia" when the training has dates, "Módulo" when none of its parts has one
  const word = partWord(assignedTracks.filter(track => track.sipatEventId === experience.track.sipatEventId).map(track => track.dayDate).concat(experience.track.dayDate));
  const dayDate = formatDayDate(experience.track.dayDate);
  const markers = activities
    .filter(item => item.lessonId === selectedLesson?.id && item.timeMilliseconds !== null)
    .map(item => ({ id: item.id, seconds: item.timeMilliseconds! / 1000, title: item.module.title, done: item.outcome !== null }));
  // the games between the videos and after them, each after the last video that comes before it
  const playlistGames = activities.filter(item => item.timeMilliseconds === null).map(item => ({
    id: item.id, title: item.module.title, outcome: item.outcome,
    afterLessonId: experience.lessons.filter(lesson => lesson.position <= item.afterVideoCount).at(-1)?.id ?? null,
  }));
  // where the person is in the list of the day, and what "Próximo" leads to: the next in it, a video or a game
  const steps = daySteps(experience.lessons, playlistGames);
  const place = dayPlace(steps, selectedLesson?.id, openedGames);
  // where to go when the day is over: the next day of the same SIPAT, or back to the week; a day still to come only says when
  const following = dayPosition === null ? undefined : assignedTracks.find(track =>
    track.sipatEventId === experience.track.sipatEventId && track.dayPosition === dayPosition + 1);
  const nextDay = following && !isClosed(following) ? following : undefined;
  const opening = following && isClosed(following) ? opensLine(following, word) : null;
  const back = <Link className="day-back" to={trainingPath}><ArrowLeft aria-hidden="true" /> Seu treinamento</Link>;

  if (isClosed(experience.track)) {
    return <main className="learning-page day-page">
      <DayClosed
        action={<Link className="day-done-action bg-[var(--learner-progress-accent)]! text-[var(--learner-forest)]!" to={trainingPath}>Voltar ao seu treinamento <ArrowRight aria-hidden="true" /></Link>}
        back={back}
        date={dayDate}
        opens={opensWhen(experience.track.opensOn!)}
        position={dayPosition}
        title={dayTitle ?? trackTitle}
        word={word}
      />
    </main>;
  }

  /**
   * "Próximo": a video comes to the stage; a game opens over it and, once played or skipped, leads to what comes after.
   * `play`: the day is going on by itself (the countdown closed), so the video that comes to the stage starts too.
   */
  function goForward(opened: readonly string[] = openedGames, play = false) {
    const { next } = dayPlace(steps, selectedLesson?.id, opened);
    if (next?.kind === 'video') {
      if (play) playAsked.current = true;
      void selectLesson(next.lesson);
    } else if (next) {
      // the countdown does not come back when the game closes
      setGoingOn(false);
      playerRef.current?.pause();
      startActivity.current?.(next.id, () => goForward([...opened, next.id], play));
    }
  }
  // what the countdown over the finished video leads to: the same step "Próximo" would take
  const upNext = goingOn && !playingGame ? place.next : null;

  return (
    <main className="learning-page day-page">
      <DayTop
        back={back}
        currentId={selectedLesson?.id ?? null}
        date={dayDate}
        position={dayPosition}
        standing={standing}
        subtitle={dayTitle && dayTitle !== trackTitle ? trackTitle : null}
        title={dayTitle ?? trackTitle}
        word={word}
      />

      <DayFinish
          action={nextDay
            ? <Link className="day-done-action" to={getTrackPath(nextDay, assignedTracks)}>Ir para o {word} {nextDay.dayPosition} <ArrowRight aria-hidden="true" /></Link>
            : <Link className="day-done-action" to={trainingPath}>Voltar ao seu treinamento <ArrowRight aria-hidden="true" /></Link>}
          closeKey={trackId}
          complete={standing.isComplete}
          key={trackId}
          note={opening}
          position={dayPosition}
          word={word}
      />

      <div className="day-layout min-[1101px]:grid-rows-[auto_1fr]">
        <section aria-label="Vídeo" className="day-stage">
          {selectedLesson && (apiTrackId
            // the like sits beside the name of the video, as people expect it
            ? <div className="flex items-end justify-between gap-3">
                <DayStageHead className="min-w-0 flex-1" key={selectedLesson.id} lesson={selectedLesson} standing={standing} />
                <VideoLikeButton key={`like-${selectedLesson.id}`} lessonId={selectedLesson.id}
                  onWriting={handleLikeBoxWriting} trackId={apiTrackId} />
              </div>
            : <DayStageHead key={selectedLesson.id} lesson={selectedLesson} standing={standing} />)}

          <div className="learning-player-frame day-player">
            {selectedLesson?.isBonus ? (
              selectedLesson.provider && selectedLesson.externalId
                ? <ExternalVideoPlayer externalId={selectedLesson.externalId} key={selectedLesson.id}
                  provider={selectedLesson.provider} title={selectedLesson.title} />
                : <div className="learning-player-state" role="alert">
                  <span aria-hidden="true" className="learning-player-icon">!</span>
                  <h2>Vídeo indisponível</h2>
                  <p>Este vídeo extra não pôde ser aberto. Siga para o próximo.</p>
                </div>
            ) : activeSession && selectedLesson && isExternalLesson(selectedLesson) ? (
              <ExternalVideoPlayer
                externalId={selectedLesson.externalId!}
                // aula já concluída pode ser revista livremente; as demais só andam até onde a pessoa já assistiu
                furthest={selectedLesson.isCompleted ? Number.POSITIVE_INFINITY : selectedLesson.lastPlaybackPositionMilliseconds / 1000}
                key={`${selectedLesson.id}-${activeSession.sessionId}`}
                onEvent={handlePlayerEvent}
                provider={selectedLesson.provider!}
                ref={playerRef}
                resumeAt={selectedLesson.lastPlaybackPositionMilliseconds / 1000}
                rules={{ watchInOrder: true, fixedSpeed: true }}
                title={selectedLesson.title}
              />
            ) : activeSession && selectedLesson ? (
              <>
                <SipatVideoPlayer
                  audioTracks={activeSession.audioTracks?.map(track => ({ src: track.url, language: track.language, label: track.label }))}
                  signLanguage={activeSession.signLanguageUrl}
                  captions={activeSession.captions?.map(caption => ({ src: caption.url, language: caption.language, label: caption.label }))}
                  checkpoints={markers}
                  // aula já concluída pode ser revista livremente; as demais só andam até onde a pessoa já assistiu
                  furthest={selectedLesson.isCompleted ? Number.POSITIVE_INFINITY : selectedLesson.lastPlaybackPositionMilliseconds / 1000}
                  key={`${selectedLesson.id}-${activeSession.sessionId}`}
                  onEvent={handlePlayerEvent}
                  pauseAtCheckpoints={false}
                  ref={playerRef}
                  resumeAt={selectedLesson.lastPlaybackPositionMilliseconds / 1000}
                  rules={{ watchInOrder: true, fixedSpeed: true }}
                  sources={(activeSession.sources ?? [{ url: activeSession.url, quality: null, fallbackUrl: null }]).map(source => ({ src: source.url, quality: source.quality ?? undefined, fallback: source.fallbackUrl ?? undefined }))}
                  title={selectedLesson.title}
                  videoRef={videoRef}
                />
                {upNext && (
                  <UpNextCard
                    key={upNext.kind === 'video' ? upNext.lesson.id : upNext.id}
                    kind={upNext.kind}
                    onCancel={() => setGoingOn(false)}
                    onPlay={() => { setGoingOn(false); goForward(openedGames, true); }}
                    title={upNext.kind === 'video' ? upNext.lesson.title : playlistGames.find(game => game.id === upNext.id)?.title ?? 'Jogo'}
                  />
                )}
                {activeSession.isDevelopmentDemo && (
                  <p className="learning-demo-notice" role="note">
                    Vídeo de demonstração. O progresso registrado aqui não comprova participação oficial.
                  </p>
                )}
              </>
            ) : (
              <div className="learning-player-state" aria-live="polite" role={playbackError ? 'alert' : 'status'}>
                <span aria-hidden="true" className="learning-player-icon">
                  {playbackError ? '!' : '▶'}
                </span>
                <h2>{playbackError ? 'Vídeo indisponível' : 'Preparando seu vídeo'}</h2>
                <p>
                  {playbackError || (isStartingPlayback
                    ? 'Estamos preparando uma sessão segura de reprodução.'
                    : 'Selecione um vídeo para começar.')}
                </p>
                {playbackError && (
                  <button
                    className="button button-secondary"
                    onClick={() => setPlaybackRetry((value) => value + 1)}
                    type="button"
                  >
                    Tentar novamente
                  </button>
                )}
              </div>
            )}
          </div>

          {selectedLesson && (
            <DayControls
              busy={switchingLesson}
              canGoBack={!!previousLesson}
              canGoForward={!!place.next || !!nextDay}
              closed={opening}
              lesson={selectedLesson}
              onBack={() => { if (previousLesson) void selectLesson(previousLesson); }}
              onForward={() => { if (place.next) goForward(); else if (nextDay) leaveTo(getTrackPath(nextDay, assignedTracks), nextDay.id); }}
            />
          )}

          {selectedLesson?.isBonus && selectedLesson.provider && selectedLesson.externalId && (
            <div className="day-outside">
              <ExternalVideoLink externalId={selectedLesson.externalId} provider={selectedLesson.provider} />
            </div>
          )}

          {/* quiet while it saves by itself: only someone waiting on a save, or a save that failed, is told */}
          <div className="day-notices">
            <span className="day-save" role="status">
              {isSaving && (switchingLesson || saveFailed) ? 'Salvando seu progresso...' : saveFailed ? saveMessage : ''}
            </span>
            {saveFailed && <button className="button button-secondary" disabled={isSaving}
              onClick={() => void playerRef.current?.requestSave('pause')} type="button">Tentar salvar progresso</button>}
          </div>

          {unsavedExit && (
            <Dialog
              busy={isSaving}
              description="Não conseguimos salvar o que você assistiu agora há pouco. Se sair agora, essa parte do vídeo não vai contar."
              onClose={() => setUnsavedExit(null)}
              size="sm"
              title="Seu progresso não foi salvo"
            >
              <DialogActions>
                <Button disabled={isSaving} onClick={() => { const go = unsavedExit; setUnsavedExit(null); go(); }} variant="outline">
                  Sair sem salvar
                </Button>
                <Button data-autofocus disabled={isSaving} onClick={() => void retryUnsavedExit()}>
                  {isSaving ? 'Salvando...' : 'Tentar de novo'}
                </Button>
              </DialogActions>
            </Dialog>
          )}

          {selectedLesson?.description && <DayAbout description={selectedLesson.description} key={`about-${selectedLesson.id}`} />}
        </section>

        <aside aria-label="Conteúdo do dia" className="day-rail min-[1101px]:row-span-2">
          <DayPlaylist
            busy={switchingLesson}
            // the video playing again is where the person is, whatever game came before that
            currentGameId={isPlaying ? null : place.gameId}
            currentId={selectedLesson?.id ?? null}
            games={playlistGames}
            lessons={experience.lessons}
            onStartGame={id => startActivity.current?.(id)}
            onSelect={lesson => void selectLesson(lesson)}
            playing={isPlaying}
            standing={standing}
          />
          <LearningActivitiesPanel
            trackId={apiTrackId ?? experience.track.id}
            lessonId={selectedLesson?.id ?? null}
            lessonPosition={selectedLesson?.position ?? 1}
            boundaryBefore={boundaryBefore}
            onActivities={setActivities}
            onPlayingGame={handlePlayingGame}
            startRef={startActivity}
            playbackKey={activeSession?.sessionId}
            videoRef={videoRef}
          />
        </aside>

        {/* under the video; on a phone, after the videos of the day */}
        {selectedLesson && apiTrackId && (
          <VideoComments
            className="min-w-0 max-[860px]:mb-14 min-[1101px]:col-start-1"
            drafts={commentDrafts.current}
            key={`comments-${selectedLesson.id}`}
            lessonId={selectedLesson.id}
            onWriting={handleWriting}
            trackId={apiTrackId}
          />
        )}
      </div>
    </main>
  );
}
