import { useEffect, useState } from 'react';
import type { VideoComment, VideoCommentPage } from '@/api';
import type { CommentWriting } from '@/learning/door/learnerDoor';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { sayError } from '@/lib/errorMessage';

/** Whether the company had its comments on the last time they were asked: the next video's keep their place while they load. */
export let wereOpen = false;

/**
 * The comments of the video, asked once they are near (`near`), and what the person does with the list: publish, ask
 * for more, take one out. `onPublished`: what was written has been sent.
 */
export function useVideoComments({ trackId, lessonId, near, onPublished }: {
  trackId: string; lessonId: string; near: boolean; onPublished: () => void;
}) {
  const { comments } = useLearnerDoor();
  const [page, setPage] = useState<VideoCommentPage | null>(null);
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [loadingMore, setLoadingMore] = useState(false);
  const [notice, setNotice] = useState('');
  // what just arrived by the person's own hand slides in; the rest is simply there
  const [fresh, setFresh] = useState<number | null>(null);

  useEffect(() => {
    if (!near) return undefined;
    let current = true;
    setFailure('');
    comments.list(trackId, lessonId).then(
      loaded => { if (current) { wereOpen = loaded.available; setPage(loaded); } },
      (error: unknown) => { if (current) setFailure(sayError(error)); });
    return () => { current = false; };
  }, [comments, near, trackId, lessonId, attempt]);

  const change = (id: number, next: (comment: VideoComment) => VideoComment) => setPage(current => current && {
    ...current, items: current.items.map(item => (item.id === id ? next(item) : item)),
  });
  const drop = (id: number) => setPage(current => current && {
    ...current, total: Math.max(0, current.total - 1), items: current.items.filter(item => item.id !== id),
  });
  const publish = async (writing: CommentWriting, body: string) => {
    const sent = await writing.send(trackId, lessonId, body);
    setPage(current => {
      if (!current || current.items.some(item => item.id === sent.id)) return current;
      return { ...current, total: current.total + 1, items: [sent, ...current.items] };
    });
    setFresh(sent.id);
    onPublished();
    setNotice('Comentário publicado.');
  };
  const more = async () => {
    setLoadingMore(true);
    setNotice('');
    try {
      const next = await comments.list(trackId, lessonId, page?.items.at(-1)?.id);
      setPage(current => current && {
        ...next, items: [...current.items, ...next.items.filter(item => !current.items.some(known => known.id === item.id))],
      });
    } catch (error) { setNotice(sayError(error)); } finally { setLoadingMore(false); }
  };

  const retry = () => setAttempt(value => value + 1);
  return { page, failure, retry, loadingMore, notice, setNotice, fresh, change, drop, publish, more };
}
