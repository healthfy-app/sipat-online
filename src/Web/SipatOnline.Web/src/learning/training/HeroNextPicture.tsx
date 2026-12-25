import { Play } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { LearningLessonProgress, LearningTrackCard } from '@/api';
import { getCourseCover } from '@/learning/courseCover';
import { getTrackProgress } from '@/learning/learningHelpers';
import LessonPicture from '@/learning/LessonPicture';

/** The picture of what comes next: the same way in as the button, for the pointer only. */
export function HeroNextPicture({ nextTrack, lesson, path, started }: {
  nextTrack: LearningTrackCard; lesson: LearningLessonProgress | null; path: string; started: boolean;
}) {
  return <Link aria-hidden="true" className="group relative block aspect-video w-full self-center overflow-hidden rounded-[1.25rem] bg-forest-deep shadow-[0_26px_50px_-22px_rgb(0_0_0/75%),0_0_0_1px_rgb(255_255_255/14%)] transition-[translate] duration-300 ease-out motion-safe:hover:-translate-y-1 max-[800px]:hidden" tabIndex={-1} to={path}>
    <LessonPicture className="block size-full object-cover" cover={nextTrack.sipatCoverUrl ?? getCourseCover(nextTrack.title)} eager lesson={lesson} />
    <span className="absolute inset-0 bg-linear-to-t from-forest-deep/75 to-transparent to-55%" />
    <span className="absolute top-1/2 left-1/2 grid size-13 -translate-1/2 place-items-center rounded-full bg-signal text-forest-deep shadow-[0_10px_26px_rgb(0_0_0/45%)] transition-[scale] duration-200 ease-out motion-safe:group-hover:scale-110">
      <Play className="ml-1 size-6" fill="currentColor" strokeWidth={0} />
    </span>
    {started && <span className="absolute inset-x-4 bottom-3.5 h-1.5 overflow-hidden rounded-full bg-white/30"><span className="block h-full rounded-full bg-signal" style={{ width: `${getTrackProgress(nextTrack)}%` }} /></span>}
  </Link>;
}
