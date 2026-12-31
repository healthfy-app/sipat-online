import type { LearningTrackCard } from '@/api';
import { ExternalVideoLink, type PlayerEvent } from '@sipat/video-player';
import { useLearnerDoor } from '../door/useLearnerDoor';
import { DayPlayer } from './DayPlayer';
import { DaySaveNotice, UnsavedExitDialog } from './DayNotices';
import { DayAbout, DayControls } from './DayParts';
import { DayStageTitle } from './DayStageTitle';
import { DayUpNext } from './DayUpNext';
import { dayOutside, dayStage } from './dayStyles';
import type { DayView } from './dayView';
import type { LearnerDay } from './useLearnerDay';

/** The stage of the day: the video on it, with its name, the way back and forth and what is said about its saving. */
export function DayStageColumn({ day, view, assignedTracks, onEvent }: {
  day: LearnerDay;
  view: DayView;
  assignedTracks: LearningTrackCard[];
  onEvent: (event: PlayerEvent) => void | Promise<boolean>;
}) {
  const { paths } = useLearnerDoor();
  const { load, countdown, saves, guard, goForward, playerRef, videoRef } = day;
  const { selectedLesson } = load;
  const { previousLesson, standing, steps, place, nextDay, opening, playlistGames } = view;
  const { goingOn, playingGame, setGoingOn, openedGames } = countdown;
  const forward = (play = false) => goForward(steps, guard.selectLesson, openedGames, play);
  // what the countdown over the finished video leads to: the same step "Próximo" would take
  const upNext = goingOn && !playingGame ? place.next : null;

  return (
    <section aria-label="Vídeo" className={dayStage} data-day-stage>
      {selectedLesson && <DayStageTitle lesson={selectedLesson} onWriting={countdown.handleLikeBoxWriting} standing={standing} trackId={load.apiTrackId} />}

      <DayPlayer
        activities={load.activities}
        error={saves.playbackError}
        lesson={selectedLesson}
        onEvent={onEvent}
        onRetry={saves.retryPlayback}
        playerRef={playerRef}
        session={saves.activeSession}
        starting={saves.isStartingPlayback}
        videoRef={videoRef}
      >
        {upNext && (
          <DayUpNext games={playlistGames} onCancel={() => setGoingOn(false)} onPlay={() => { setGoingOn(false); forward(true); }} step={upNext} />
        )}
      </DayPlayer>

      {selectedLesson && (
        <DayControls
          busy={guard.switchingLesson}
          canGoBack={!!previousLesson}
          canGoForward={!!place.next || !!nextDay}
          closed={opening}
          lesson={selectedLesson}
          onBack={() => { if (previousLesson) void guard.selectLesson(previousLesson); }}
          onForward={() => { if (place.next) forward(); else if (nextDay) guard.leaveTo(paths.day(nextDay, assignedTracks), nextDay.id); }}
        />
      )}

      {selectedLesson?.isBonus && selectedLesson.provider && selectedLesson.externalId && (
        <div className={dayOutside}>
          <ExternalVideoLink externalId={selectedLesson.externalId} provider={selectedLesson.provider} />
        </div>
      )}

      <DaySaveNotice changed={saves.dayChangedMessage} failed={saves.saveFailed} message={saves.saveMessage}
        onRetry={() => void playerRef.current?.requestSave('pause')} saving={saves.isSaving} waiting={guard.switchingLesson} />

      {guard.unsavedExit && (
        <UnsavedExitDialog onLeave={guard.leaveUnsaved} onRetry={() => void guard.retryUnsavedExit()} onStay={guard.stay} saving={saves.isSaving} />
      )}

      {selectedLesson?.description && <DayAbout description={selectedLesson.description} key={`about-${selectedLesson.id}`} />}
    </section>
  );
}
