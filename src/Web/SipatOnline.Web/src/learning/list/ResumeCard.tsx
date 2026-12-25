import { Play } from 'lucide-react';
import { Link } from 'react-router-dom';
import { getCourseCover } from '@/learning/courseCover';
import { cn } from '@/lib/utils';
import LessonPicture from '@/learning/LessonPicture';
import { playOnArrival, type getResumePoint } from '@/learning/trainings';

/** Where the person stopped: one tap back into the video, without going through the page of its training. */
export function ResumeCard({ resume, trainingTitle }: { resume: NonNullable<ReturnType<typeof getResumePoint>>; trainingTitle: string }) {
  return <Link className={cn('group grid w-full max-w-[26rem] grid-cols-[auto_minmax(0,1fr)] items-center gap-3.5 rounded-[1.25rem] bg-white/8 p-2.5 pr-4 min-[480px]:grid-cols-[auto_minmax(0,1fr)_auto] text-white no-underline',
    'shadow-[inset_0_0_0_1px_rgb(255_255_255/14%)] transition-[background-color,scale] duration-200 ease-out hover:bg-white/14 active:scale-[0.98] focus-visible:outline-3! focus-visible:outline-offset-2! focus-visible:outline-signal!')}
    state={playOnArrival} to={resume.path}>
    <span className="relative block aspect-video w-28 overflow-hidden rounded-xl bg-forest-deep max-[400px]:w-24">
      <LessonPicture className="block size-full object-cover" cover={resume.track.sipatCoverUrl ?? getCourseCover(resume.track.title)} eager lesson={resume.lesson} />
      {/* on a narrow phone the mark to play is on the picture, and the words take the room */}
      <span aria-hidden="true" className="absolute top-1/2 left-1/2 grid size-8 -translate-1/2 place-items-center rounded-full bg-signal text-forest-deep min-[480px]:hidden">
        <Play className="ml-0.5 size-3.5" fill="currentColor" strokeWidth={0} />
      </span>
      <span aria-hidden="true" className="absolute inset-x-0 bottom-0 h-1 bg-white/30"><span className="block h-full bg-signal" style={{ width: `${resume.lesson.watchedPercentage}%` }} /></span>
    </span>
    <span className="grid gap-0.5">
      <span className="text-[0.8125rem] leading-tight font-extrabold text-signal">Continue de onde parou</span>
      <strong className="truncate text-[0.9375rem] leading-snug font-bold" data-no-translate>{resume.lesson.title}</strong>
      <span className="truncate text-[0.8125rem] leading-tight font-semibold text-white/75" data-no-translate>{trainingTitle}</span>
    </span>
    <span aria-hidden="true" className="hidden size-10 place-items-center rounded-full bg-signal text-forest-deep transition-[scale] duration-200 ease-out min-[480px]:grid motion-safe:group-hover:scale-108">
      <Play className="ml-0.5 size-[1.125rem]" fill="currentColor" strokeWidth={0} />
    </span>
  </Link>;
}
