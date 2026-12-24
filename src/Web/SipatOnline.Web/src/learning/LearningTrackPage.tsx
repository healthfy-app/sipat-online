import { ArrowLeft, ArrowRight } from 'lucide-react';
import { useEffect, useEffectEvent, useRef } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import LearningActivitiesPanel from '@/LearningActivitiesPanel';
import {
  formatDayDate,
  getTrackDisplayTitle,
  getTrackPath,
  isClosed,
  opensLine,
  type LearningSummary,
} from './learningHelpers';
import LoadingState from '@/LoadingState';
import { ExternalVideoLink, type PlayerEvent, type SipatVideoPlayerHandle } from '@sipat/video-player';
import VideoComments from '@/comments/VideoComments';
import VideoLikeButton from '@/comments/VideoLikeButton';
import { opensWhen } from '@/trainings/dayOpening';
import { partWord } from '@/trainings/partWord';
import UpNextCard from './UpNextCard';
import { askedLesson } from './day/loadDay';
import { DayError } from './day/DayError';
import { DayFinish } from './day/DayFinish';
import { DaySaveNotice, UnsavedExitDialog } from './day/DayNotices';
import { DayAbout, DayClosed, DayControls, DayPlaylist, DayStageHead, DayTop } from './day/DayParts';
import { DayPlayer } from './day/DayPlayer';
import { dayPlace, dayStanding, daySteps } from './day/dayLessons';
import { useCountdown } from './day/useCountdown';
import { useDayAdvance } from './day/useDayAdvance';
import { useDayLoad } from './day/useDayLoad';
import { useDayTraining } from './day/useDayTraining';
import { useLeaveGuard } from './day/useLeaveGuard';
import { usePlaybackSaves } from './day/usePlaybackSaves';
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
  const [query] = useSearchParams();
  const askedVideoId = query.get('video');
  // what the address asks for (?video=, or ?lesson= to resume): read when the day arrives, and followed while on it
  const asked = useRef({ video: askedVideoId, lesson: resumeLessonId });
  asked.current = { video: askedVideoId, lesson: resumeLessonId };
  const videoRef = useRef<HTMLVideoElement>(null);
  const playerRef = useRef<SipatVideoPlayerHandle>(null);

  const {
    assignedTracks, experience, setExperience, experienceRef, apiTrackId,
    selectedLessonId, setSelectedLessonId, selectedLesson, selectedLessonRef,
    activities, setActivities, isLoading, error, reload, readAgain,
  } = useDayLoad(trackId, participantId, asked);
  const {
    isPlaying, setIsPlaying, playingGame, handlePlayingGame, openedGames, setOpenedGames,
    goingOn, setGoingOn, goOnAfter, commentDrafts, handleWriting, handleLikeBoxWriting,
  } = useCountdown(selectedLessonId, selectedLessonRef);
  const {
    activeSession, isStartingPlayback, playbackError, isSaving, saveFailed, saveMessage, saveInFlightRef,
    savePlayback, handleVideoEnded, sendQuality, dropSession, retryPlayback, dayChangedMessage, dismissDayChanged,
  } = usePlaybackSaves({ apiTrackId, selectedLessonId, selectedLesson, selectedLessonRef, setExperience, goOnAfter, reload: readAgain });
  const {
    switchingLesson, startingDay, leaveTo, selectLesson, unsavedExit, retryUnsavedExit, stay, leaveUnsaved,
  } = useLeaveGuard({ playerRef, videoRef, saveInFlightRef, saveFailed, selectedLessonId, setSelectedLessonId, setOpenedGames });
  const { startActivity, goForward } = useDayAdvance({
    experience, selectedLesson, activities, sessionId: activeSession?.sessionId, startingDay, playerRef, videoRef, setGoingOn,
    dayChanged: dayChangedMessage,
  });
  const trainingPath = useDayTraining(assignedTracks, experience, setSummary);

  // another video of the same day asked by the address: it comes to the stage as a tap on the list brings it (what was
  // watched is saved first), and the day is not loaded again
  const followAddress = useEffectEvent(() => {
    const lesson = experienceRef.current && askedLesson(experienceRef.current.lessons, asked.current);
    if (lesson) void selectLesson(lesson);
  });
  useEffect(() => { followAddress(); }, [askedVideoId, resumeLessonId]);

  function handlePlayerEvent(event: PlayerEvent): void | Promise<boolean> {
    switch (event.type) {
      case 'save':
        return savePlayback(event.reason, event.positionMs, event.range);
      case 'playing':
        setIsPlaying(true);
        dismissDayChanged();
        // watching the finished video again cancels the countdown
        setGoingOn(false);
        if (activeSession?.expiresAt && Date.parse(activeSession.expiresAt) <= Date.now()) {
          playerRef.current?.pause();
          dropSession('Sua sessão de vídeo expirou. Inicie uma nova sessão para continuar.');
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
        dropSession('Não foi possível carregar o vídeo. Verifique sua conexão e tente novamente.');
        return;
      case 'quality':
        sendQuality(event.summary);
        return;
    }
  }

  if (isLoading) {
    return <LoadingState className="learning-state">Carregando o dia...</LoadingState>;
  }

  if (error || !experience) {
    return <DayError message={error} onRetry={reload} />;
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

  const forward = (play = false) => goForward(steps, selectLesson, openedGames, play);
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

          <DayPlayer
            activities={activities}
            error={playbackError}
            lesson={selectedLesson}
            onEvent={handlePlayerEvent}
            onRetry={retryPlayback}
            playerRef={playerRef}
            session={activeSession}
            starting={isStartingPlayback}
            videoRef={videoRef}
          >
            {upNext && (
              <UpNextCard
                key={upNext.kind === 'video' ? upNext.lesson.id : upNext.id}
                kind={upNext.kind}
                onCancel={() => setGoingOn(false)}
                onPlay={() => { setGoingOn(false); forward(true); }}
                title={upNext.kind === 'video' ? upNext.lesson.title : playlistGames.find(game => game.id === upNext.id)?.title ?? 'Jogo'}
              />
            )}
          </DayPlayer>

          {selectedLesson && (
            <DayControls
              busy={switchingLesson}
              canGoBack={!!previousLesson}
              canGoForward={!!place.next || !!nextDay}
              closed={opening}
              lesson={selectedLesson}
              onBack={() => { if (previousLesson) void selectLesson(previousLesson); }}
              onForward={() => { if (place.next) forward(); else if (nextDay) leaveTo(getTrackPath(nextDay, assignedTracks), nextDay.id); }}
            />
          )}

          {selectedLesson?.isBonus && selectedLesson.provider && selectedLesson.externalId && (
            <div className="day-outside">
              <ExternalVideoLink externalId={selectedLesson.externalId} provider={selectedLesson.provider} />
            </div>
          )}

          <DaySaveNotice changed={dayChangedMessage} failed={saveFailed} message={saveMessage}
            onRetry={() => void playerRef.current?.requestSave('pause')} saving={isSaving} waiting={switchingLesson} />

          {unsavedExit && (
            <UnsavedExitDialog onLeave={leaveUnsaved} onRetry={() => void retryUnsavedExit()} onStay={stay} saving={isSaving} />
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
