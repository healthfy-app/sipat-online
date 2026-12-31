import { isClosed, type LearningSummary } from './learningHelpers';
import LoadingState from '@/components/LoadingState';
import { cn } from '@/lib/utils';
import VideoComments from '@/comments/VideoComments';
import { opensWhen } from '@/trainings/dayOpening';
import { DayError } from './day/DayError';
import { DayFinish } from './day/DayFinish';
import { DayAction } from './day/DayDone';
import { DayRail } from './day/DayRail';
import { DayStageColumn } from './day/DayStageColumn';
import { dayLayout, dayPage } from './day/dayStyles';
import { DayBack, DayClosed, DayTop } from './day/DayTop';
import { dayView } from './day/dayView';
import { playerEventHandler } from './day/playerEvents';
import { useLearnerDay } from './day/useLearnerDay';
import { useLearnerDoor } from './door/useLearnerDoor';
import { loadingPanel } from './pageStyles';

export default function LearningTrackPage(props: {
  /** Who is signed in: the list of days the trainings' pages read a moment ago is theirs. */
  participantId?: string;
  resumeLessonId: string | null;
  setSummary?: (summary: LearningSummary | null) => void;
  trackId: string;
}) {
  const { isParticipant, paths } = useLearnerDoor();
  const day = useLearnerDay(props);
  const { assignedTracks, experience, apiTrackId, selectedLesson, activities, isLoading, error, reload } = day.load;
  const { trainingPath, countdown } = day;

  if (isLoading) {
    return <LoadingState className={loadingPanel}>Carregando o dia...</LoadingState>;
  }

  if (error || !experience) {
    return <DayError message={error} onRetry={reload} />;
  }

  const view = dayView({ experience, selectedLesson, assignedTracks, activities, openedGames: countdown.openedGames });
  const { standing, trackTitle, dayTitle, dayPosition, word, dayDate, nextDay, opening } = view;
  const back = <DayBack to={trainingPath} />;

  if (isClosed(experience.track)) {
    return <main className={dayPage}>
      <DayClosed
        action={<DayAction className="bg-signal text-forest" to={trainingPath}>Voltar ao seu treinamento</DayAction>}
        back={back}
        date={dayDate}
        opens={opensWhen(experience.track.opensOn!)}
        position={dayPosition}
        title={dayTitle ?? trackTitle}
        word={word}
      />
    </main>;
  }

  return (
    <main className={dayPage}>
      <DayTop
        back={back}
        date={dayDate}
        position={dayPosition}
        standing={standing}
        subtitle={dayTitle && dayTitle !== trackTitle ? trackTitle : null}
        title={dayTitle ?? trackTitle}
        word={word}
      />

      <DayFinish
        action={nextDay
          ? <DayAction to={paths.day(nextDay, assignedTracks)}>Ir para o {word} {nextDay.dayPosition}</DayAction>
          : <DayAction to={trainingPath}>Voltar ao seu treinamento</DayAction>}
        closeKey={apiTrackId && isParticipant ? `${apiTrackId}:${props.participantId ?? ''}` : undefined}
        complete={standing.isComplete}
        key={props.trackId}
        note={opening}
        position={dayPosition}
        word={word}
      />

      <div className={cn(dayLayout, 'min-[1101px]:grid-rows-[auto_1fr]')}>
        <DayStageColumn assignedTracks={assignedTracks} day={day} onEvent={playerEventHandler(day)} view={view} />

        <DayRail day={day} experience={experience} view={view} />

        {/* under the video; on a phone, after the videos of the day */}
        {selectedLesson && apiTrackId && (
          <VideoComments
            className="min-w-0 max-[860px]:mb-14 min-[1101px]:col-start-1"
            drafts={countdown.commentDrafts.current}
            key={`comments-${selectedLesson.id}`}
            lessonId={selectedLesson.id}
            onWriting={countdown.handleWriting}
            trackId={apiTrackId}
          />
        )}
      </div>
    </main>
  );
}
