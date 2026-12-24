import LearningActivitiesPanel from '@/learning/LearningActivitiesPanel';
import type { LearningExperience } from '@/api';
import { cn } from '@/lib/utils';
import { DayPlaylist } from './DayPlaylist';
import { dayRail } from './dayStyles';
import type { DayView } from './dayView';
import type { LearnerDay } from './useLearnerDay';

/** Beside the stage: the videos of the day and the games between them. */
export function DayRail({ day, view, experience }: { day: LearnerDay; view: DayView; experience: LearningExperience }) {
  const { load, countdown, saves, guard, startActivity, videoRef } = day;
  const { selectedLesson } = load;
  return (
    <aside aria-label="Conteúdo do dia" className={cn(dayRail, 'min-[1101px]:row-span-2')} data-day-rail>
      <DayPlaylist
        busy={guard.switchingLesson}
        // the video playing again is where the person is, whatever game came before that
        currentGameId={countdown.isPlaying ? null : view.place.gameId}
        currentId={selectedLesson?.id ?? null}
        games={view.playlistGames}
        lessons={experience.lessons}
        onStartGame={id => startActivity.current?.(id)}
        onSelect={lesson => void guard.selectLesson(lesson)}
        playing={countdown.isPlaying}
        standing={view.standing}
      />
      <LearningActivitiesPanel
        trackId={load.apiTrackId ?? experience.track.id}
        lessonId={selectedLesson?.id ?? null}
        lessonPosition={selectedLesson?.position ?? 1}
        boundaryBefore={view.boundaryBefore}
        onActivities={load.setActivities}
        onPlayingGame={countdown.handlePlayingGame}
        startRef={startActivity}
        playbackKey={saves.activeSession?.sessionId}
        videoRef={videoRef}
      />
    </aside>
  );
}
