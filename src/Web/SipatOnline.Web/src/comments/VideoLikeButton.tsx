import { Check, Heart, X } from 'lucide-react';
import { AnimatePresence, motion, useReducedMotion } from 'motion/react';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { getVideoLike, saveVideoLike, sendVideoComment, type VideoComment, type VideoLike } from '@/api';
import { cn } from '@/lib/utils';
import { MAXIMUM, sayError } from './commentText';

/** The red of a heart: the one colour everybody reads as "liked". */
const heartRed = '#ff4d6d';
/** After this many "Agora não", the box does not come back in this browser. */
const DECLINES_TO_STOP = 2;
const declinedKey = 'sipat:like-ask-declined';
/** The box goes away by itself when the person did not touch it. */
const ASK_SECONDS = 9;

/** The videos whose box already showed in this visit: liking again does not ask again. */
const askedThisVisit = new Set<string>();

function declines(): number {
  try { return Number(localStorage.getItem(declinedKey)) || 0; } catch { return 0; }
}
function decline() {
  try { localStorage.setItem(declinedKey, String(declines() + 1)); } catch { /* asked again next time, nothing more */ }
}

/** The little hearts and sparks that fly out of the button when it is liked. */
const burst = [
  { x: -30, y: -22 }, { x: -10, y: -34 }, { x: 14, y: -32 }, { x: 32, y: -18 }, { x: -24, y: 14 }, { x: 28, y: 12 },
];

/**
 * The like under the video, on the dark stage. There is no dislike. Right after a like, and only then, a small box
 * offers to leave a comment: it does not take the cursor, goes away by itself, never comes back for the same video in
 * the visit, and stops coming once the person said "Agora não" twice. Give it the lesson as `key`.
 */
export default function VideoLikeButton({ trackId, lessonId, onWriting, onCommented }: {
  trackId: string;
  lessonId: string;
  /** The person is writing in the box (or stopped): the countdown to the next video does not run over them. */
  onWriting?: (writing: boolean) => void;
  /** A comment was published from the box: the comments under the video show it at once. */
  onCommented?: (comment: VideoComment) => void;
}) {
  const reduced = useReducedMotion();
  const [state, setState] = useState<VideoLike | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [asking, setAsking] = useState(false);
  // a new like plays the burst once; coming back to a video already liked shows it still
  const [popped, setPopped] = useState(0);

  useEffect(() => {
    let current = true;
    getVideoLike(trackId, lessonId).then(loaded => { if (current) setState(loaded); }, () => undefined);
    return () => { current = false; };
  }, [trackId, lessonId]);

  if (!state) return <span aria-hidden="true" className="inline-block h-11 w-28 shrink-0" />;

  const toggle = async () => {
    if (busy) return;
    const liked = !state.liked;
    const before = state;
    // the tap answers at once; the server confirms, or the button goes back as it was
    setState({ ...state, liked, count: Math.max(0, state.count + (liked ? 1 : -1)) });
    setError('');
    if (liked) {
      setPopped(value => value + 1);
      if (state.canComment && !state.commented && !askedThisVisit.has(lessonId) && declines() < DECLINES_TO_STOP) {
        askedThisVisit.add(lessonId);
        setAsking(true);
      }
    } else {
      setAsking(false);
    }
    setBusy(true);
    try {
      const saved = await saveVideoLike(trackId, lessonId, liked);
      setState(current => (current ? { ...saved, commented: saved.commented || current.commented } : saved));
    } catch (failure) {
      setState(before);
      setAsking(false);
      setError(sayError(failure));
    } finally { setBusy(false); }
  };

  return (
    <div className="relative shrink-0">
      <motion.button
        aria-label={state.liked ? 'Você curtiu este vídeo. Tocar desfaz a curtida' : 'Curtir este vídeo'}
        aria-pressed={state.liked}
        className={cn(
          'relative m-0 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-full border border-solid px-4 text-[0.9375rem] font-bold transition-colors duration-150',
          'focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-(--learner-progress-accent)',
          state.liked ? 'border-white bg-white text-(--learner-forest,#0b3d2e)' : 'border-white/25 bg-white/6 text-white hover:border-white/55 hover:bg-white/12',
        )}
        onClick={() => void toggle()}
        title={state.liked ? 'Desfazer curtida' : 'Curtir'}
        type="button"
        whileTap={reduced ? undefined : { scale: 0.94 }}
      >
        <span className="relative grid size-5 place-items-center">
          <motion.span
            animate={popped > 0 && state.liked && !reduced ? { scale: [1, 1.45, 0.9, 1] } : { scale: 1 }}
            className="grid place-items-center"
            key={popped}
            transition={{ duration: 0.45, ease: [0.16, 1, 0.3, 1] }}
          >
            <Heart aria-hidden="true" className="size-5" fill={state.liked ? heartRed : 'none'} stroke={state.liked ? heartRed : 'currentColor'} strokeWidth={2.25} />
          </motion.span>
          {!reduced && popped > 0 && state.liked && <span aria-hidden="true" className="pointer-events-none absolute inset-0" key={`burst-${popped}`}>
            {burst.map((spot, index) => <motion.span
              animate={{ x: spot.x, y: spot.y, scale: [0, 1, 0.6], opacity: [0, 1, 0] }}
              className={cn('absolute top-1/2 left-1/2 -mt-1 -ml-1 size-2 rounded-full', index % 2 ? 'bg-(--learner-progress-accent,#ffd166)' : 'bg-[#ff4d6d]')}
              initial={{ x: 0, y: 0, scale: 0, opacity: 0 }}
              key={index}
              transition={{ duration: 0.6, delay: 0.05 + index * 0.015, ease: [0.2, 0.7, 0.4, 1] }}
            />)}
          </span>}
        </span>
        <span>{state.liked ? 'Curti' : 'Curtir'}</span>
        {state.count > 0 && <span className={cn('relative inline-grid overflow-hidden tabular-nums', state.liked ? 'text-(--learner-forest,#0b3d2e)/70' : 'text-white/70')}>
          <AnimatePresence initial={false} mode="popLayout">
            <motion.span
              animate={{ y: 0, opacity: 1 }}
              exit={reduced ? { opacity: 0 } : { y: state.liked ? '-100%' : '100%', opacity: 0 }}
              initial={reduced ? { opacity: 0 } : { y: state.liked ? '100%' : '-100%', opacity: 0 }}
              key={state.count}
              transition={{ duration: 0.25, ease: [0.16, 1, 0.3, 1] }}
            >{state.count.toLocaleString('pt-BR')}</motion.span>
          </AnimatePresence>
        </span>}
      </motion.button>
      <span aria-live="polite" className="sr-only" role="status">{error}</span>
      {error && <p className="absolute top-full right-0 z-30 m-0 mt-2 w-max max-w-[min(18rem,calc(100vw-2.5rem))] rounded-xl bg-white px-3 py-2 text-sm font-semibold text-destructive shadow-overlay" role="alert">{error}</p>}

      <AnimatePresence>
        {asking && <CommentAsk
          lessonId={lessonId}
          onClose={declined => { if (declined) decline(); setAsking(false); onWriting?.(false); }}
          onPublished={sent => { setState(current => current && { ...current, commented: true }); onCommented?.(sent); }}
          onWriting={onWriting}
          reduced={!!reduced}
          trackId={trackId}
        />}
      </AnimatePresence>
    </div>
  );
}

/**
 * The small box under the like: a line, a short field and two buttons. It does not take the cursor (on a phone that
 * would open the keyboard over the video); it closes with Esc, with a tap outside while empty, and by itself.
 */
function CommentAsk({ trackId, lessonId, reduced, onClose, onPublished, onWriting }: {
  trackId: string;
  lessonId: string;
  reduced: boolean;
  onClose: (declined: boolean) => void;
  onPublished: (comment: VideoComment) => void;
  onWriting?: (writing: boolean) => void;
}) {
  const id = useId();
  const frame = useRef<HTMLDivElement>(null);
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [sent, setSent] = useState(false);
  const [touched, setTouched] = useState(false);
  const [focused, setFocused] = useState(false);
  const writing = focused || text.trim().length > 0;
  const close = useRef(onClose);
  close.current = onClose;

  useEffect(() => { onWriting?.(writing); }, [onWriting, writing]);
  // untouched, it leaves by itself; once the person reaches it, it waits for them
  useEffect(() => {
    if (touched || sent) return undefined;
    const timer = window.setTimeout(() => close.current(false), ASK_SECONDS * 1000);
    return () => window.clearTimeout(timer);
  }, [touched, sent]);
  useEffect(() => {
    if (!sent) return undefined;
    const timer = window.setTimeout(() => close.current(false), 1800);
    return () => window.clearTimeout(timer);
  }, [sent]);
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape' && !busy) close.current(!sent); };
    const onDown = (event: PointerEvent) => {
      if (!frame.current?.contains(event.target as Node) && !text.trim() && !busy) close.current(false);
    };
    window.addEventListener('keydown', onKey);
    window.addEventListener('pointerdown', onDown);
    return () => { window.removeEventListener('keydown', onKey); window.removeEventListener('pointerdown', onDown); };
  }, [busy, sent, text]);

  const publish = async (event?: FormEvent) => {
    event?.preventDefault();
    const body = text.trim();
    if (!body || busy) return;
    setBusy(true);
    setError('');
    try {
      const comment = await sendVideoComment(trackId, lessonId, body);
      setSent(true);
      setText('');
      onPublished(comment);
    } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };

  return (
    <motion.div
      animate={{ opacity: 1, y: 0, scale: 1 }}
      aria-labelledby={`${id}-title`}
      className="absolute top-full right-0 z-30 mt-2.5 w-[min(22rem,calc(100vw-2.5rem))] origin-top-right rounded-2xl bg-white p-4 text-left text-[#10231d] shadow-[0_24px_48px_-18px_rgb(0_0_0/55%),0_0_0_1px_rgb(0_0_0/6%)]"
      exit={{ opacity: 0, y: reduced ? 0 : -4, scale: reduced ? 1 : 0.97, transition: { duration: 0.15 } }}
      initial={{ opacity: 0, y: reduced ? 0 : -6, scale: reduced ? 1 : 0.96 }}
      onFocusCapture={() => setTouched(true)}
      onPointerEnter={() => setTouched(true)}
      ref={frame}
      role="dialog"
      transition={{ duration: 0.28, ease: [0.16, 1, 0.3, 1] }}
    >
      <span aria-hidden="true" className="absolute -top-1.5 right-7 size-3 rotate-45 rounded-[2px] bg-white" />
      {sent
        ? <p className="m-0 flex items-center gap-2 text-[0.9375rem] font-bold" id={`${id}-title`} role="status">
            <span className="grid size-6 place-items-center rounded-full bg-(--learner-action,#0f7a3d) text-white"><Check aria-hidden="true" className="size-3.5" strokeWidth={3} /></span>
            Comentário publicado. Obrigado!
          </p>
        : <form className="grid gap-3" onSubmit={event => void publish(event)}>
            <div className="flex items-start gap-2">
              <div className="grid min-w-0 flex-1 gap-0.5">
                <p className="m-0 font-display text-base leading-snug font-extrabold" id={`${id}-title`}>Que bom que você gostou!</p>
                <p className="m-0 text-sm leading-snug font-medium text-[#4a5e57]">Quer contar o que achou do vídeo?</p>
              </div>
              <button aria-label="Fechar" className="-mt-1 -mr-1 grid size-9 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-[#4a5e57] transition-colors hover:bg-black/5 hover:text-[#10231d]"
                onClick={() => onClose(true)} type="button"><X aria-hidden="true" className="size-4.5" /></button>
            </div>
            <label className="sr-only" htmlFor={id}>Seu comentário sobre o vídeo</label>
            <textarea
              aria-describedby={error ? `${id}-error` : undefined} aria-invalid={error ? true : undefined}
              className="m-0 field-sizing-content max-h-40 min-h-[4.5rem] w-full resize-none rounded-xl border border-solid border-[#d5dfdb] bg-[#f7faf9] px-3 py-2.5 text-[0.9375rem] leading-normal font-medium text-[#10231d] transition-[border-color,background-color] duration-150 placeholder:text-[#7a8c86] focus:border-[#10231d] focus:bg-white aria-invalid:border-destructive"
              id={id} maxLength={MAXIMUM} onBlur={() => setFocused(false)} onChange={event => { setText(event.target.value); setError(''); setTouched(true); }}
              onFocus={() => setFocused(true)}
              onKeyDown={event => { if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) { event.preventDefault(); void publish(); } }}
              placeholder="Escreva aqui, se quiser" rows={2} value={text}
            />
            {error && <p className="m-0 text-sm font-semibold text-destructive" id={`${id}-error`} role="alert">{error}</p>}
            <div className="flex items-center justify-end gap-2">
              <button className="m-0 min-h-10 cursor-pointer rounded-xl border-0 bg-transparent px-3 text-sm font-bold text-[#4a5e57] transition-colors hover:bg-black/5 hover:text-[#10231d] disabled:opacity-60"
                disabled={busy} onClick={() => onClose(true)} type="button">Agora não</button>
              <button className="m-0 min-h-10 cursor-pointer rounded-xl border-0 bg-(--learner-action,#0f7a3d) px-4 text-sm font-bold text-white transition-[background-color,transform] duration-150 hover:not-disabled:bg-[#0b5a2c] active:not-disabled:scale-[0.97] disabled:cursor-default disabled:bg-[#9fb3ab]"
                disabled={busy || text.trim().length === 0} type="submit">{busy ? 'Publicando…' : 'Publicar'}</button>
            </div>
          </form>}
    </motion.div>
  );
}
