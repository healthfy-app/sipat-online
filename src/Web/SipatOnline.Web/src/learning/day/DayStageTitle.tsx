import VideoLikeButton from '@/comments/VideoLikeButton';
import type { LearningLessonProgress } from '@/api';
import type { DayStanding } from './dayLessons';
import { DayStageHead } from './DayParts';

/** The name of the video on stage; where it can be liked, the like sits beside it, as people expect. */
export function DayStageTitle({ lesson, standing, trackId, onWriting }: {
  lesson: LearningLessonProgress; standing: DayStanding; trackId: string | null; onWriting: (writing: boolean) => void;
}) {
  return trackId
    ? <div className="flex items-end justify-between gap-3">
        <DayStageHead className="min-w-0 flex-1" key={lesson.id} lesson={lesson} standing={standing} />
        <VideoLikeButton key={`like-${lesson.id}`} lessonId={lesson.id}
          onWriting={onWriting} trackId={trackId} />
      </div>
    : <DayStageHead key={lesson.id} lesson={lesson} standing={standing} />;
}
