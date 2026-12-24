import { useMemo } from 'react';
import { plain } from '@/lib/search';
import type { useUploadQueue } from '@/videoUploads/uploadQueue';
import type { LibraryItem } from './libraryItem';

type Asked = {
  items: LibraryItem[] | null;
  queue: ReturnType<typeof useUploadQueue>;
  videoSubjects: Map<string, string[]>;
  query: string;
  /** '' every video, 'none' those without an assunto, or one assunto. */
  subjectFilter: string;
  page: number;
  size: number;
};

/** The videos the page has, those the search and the assunto leave, and the ones of the page on screen. */
export function useShownVideos({ items, queue, videoSubjects, query, subjectFilter, page, size }: Asked) {
  // what this browser is sending already shows in its own progress card above
  const sendingHere = useMemo(() => new Set(queue.items.map(item => item.videoId).filter(Boolean)), [queue.items]);
  const all = useMemo(() => (items ?? []).filter(item => item.video.status !== 'Uploading' || !sendingHere.has(item.video.id)), [items, sendingHere]);
  const shown = useMemo(() => {
    const term = plain(query.trim());
    return all.filter(item => {
      if (term && !plain(item.video.title).includes(term)) return false;
      if (!subjectFilter) return true;
      const ids = videoSubjects.get(item.video.id) ?? [];
      return subjectFilter === 'none' ? ids.length === 0 : ids.includes(subjectFilter);
    });
  }, [all, query, subjectFilter, videoSubjects]);

  // a removal may leave the page asked for past the end
  const currentPage = Math.min(page, Math.max(0, Math.ceil(shown.length / size) - 1));
  const onPage = useMemo(() => shown.slice(currentPage * size, (currentPage + 1) * size), [shown, currentPage, size]);
  const onPageIds = useMemo(() => onPage.map(item => item.video.id), [onPage]);

  return { all, shown, currentPage, onPage, onPageIds };
}
