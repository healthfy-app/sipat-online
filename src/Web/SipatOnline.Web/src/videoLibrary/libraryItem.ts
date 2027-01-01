import type { CompanyVideoTraining, PlatformCourseVideo } from '@/api';

/** A video on the page: the video, and where it is used (which trainings, for a company; how many, for the operation). */
export interface LibraryItem { video: PlatformCourseVideo; trainings: CompanyVideoTraining[]; uses: number }

/** The list just loaded, keeping what did not change as it was; the same list when nothing did. */
export function keepUnchanged(known: LibraryItem[] | null, loaded: LibraryItem[]): LibraryItem[] {
  if (!known) return loaded;
  const before = new Map(known.map(item => [item.video.id, item]));
  const next = loaded.map(item => {
    const old = before.get(item.video.id);
    return old && JSON.stringify(old) === JSON.stringify(item) ? old : item;
  });
  return next.length === known.length && next.every((item, index) => item === known[index]) ? known : next;
}
