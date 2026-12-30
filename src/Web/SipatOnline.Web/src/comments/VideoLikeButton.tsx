import { AnimatePresence, motion, useReducedMotion } from 'motion/react';
import { cn } from '@/lib/utils';
import { LikeCommentBox } from './LikeCommentBox';
import { LikeCount } from './LikeCount';
import { LikeHeart } from './LikeHeart';
import { useVideoLike } from './useVideoLike';

/**
 * The like beside the name of the video, on the dark stage. There is no dislike. Every like whose comment is still
 * empty opens a small box asking for the comment of the like: a few words that stay with the like, apart from the
 * comments under the video. The box does not take the cursor and goes away by itself. Give it the lesson as `key`.
 */
export default function VideoLikeButton({ trackId, lessonId, onWriting }: {
  trackId: string;
  lessonId: string;
  /** The person is writing in the box (or stopped): the countdown to the next video does not run over them. */
  onWriting?: (writing: boolean) => void;
}) {
  const reduced = useReducedMotion();
  const { state, setState, error, asking, setAsking, popped, toggle } = useVideoLike(trackId, lessonId);

  if (!state) return <span aria-hidden="true" className="inline-block h-11 w-28 shrink-0" />;

  return (
    <div className="relative shrink-0">
      <motion.button
        aria-label={state.liked ? 'Você curtiu este vídeo. Tocar desfaz a curtida' : 'Curtir este vídeo'}
        aria-pressed={state.liked}
        className={cn(
          'relative m-0 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-full border border-solid px-4 text-[0.9375rem] font-bold transition-colors duration-150 max-[641px]:min-h-9! max-[641px]:gap-1.5 max-[641px]:px-3 max-[641px]:text-[0.8125rem]!',
          'focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-signal',
          state.liked ? 'border-white bg-white text-forest' : 'border-white/25 bg-white/6 text-white hover:border-white/55 hover:bg-white/12',
        )}
        onClick={() => void toggle()}
        title={state.liked ? 'Desfazer curtida' : 'Curtir'}
        type="button"
        whileTap={reduced ? undefined : { scale: 0.94 }}
      >
        <LikeHeart liked={state.liked} popped={popped} reduced={!!reduced} />
        <span>{state.liked ? 'Curti' : 'Curtir'}</span>
        {state.count > 0 && <LikeCount count={state.count} liked={state.liked} reduced={!!reduced} />}
      </motion.button>
      <span aria-live="polite" className="sr-only" role="status">{error}</span>
      {error && <p className="absolute top-full right-0 z-30 m-0 mt-2 w-max max-w-[min(18rem,calc(100vw-2.5rem))] rounded-xl bg-white px-3 py-2 text-sm font-semibold text-destructive shadow-overlay" role="alert">{error}</p>}

      <AnimatePresence>
        {asking && <LikeCommentBox
          lessonId={lessonId}
          onClose={() => { setAsking(false); onWriting?.(false); }}
          onPublished={saved => setState(saved)}
          onWriting={onWriting}
          reduced={!!reduced}
          trackId={trackId}
        />}
      </AnimatePresence>
    </div>
  );
}
