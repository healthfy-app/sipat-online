import { Check, X } from 'lucide-react';
import { motion } from 'motion/react';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import type { VideoLike } from '@/api';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { sayError } from '@/lib/errorMessage';
import { useSending } from '@/lib/useSending';
import { easeOut } from '@/ui/motion';
import { MAXIMUM } from './commentText';

/** The box goes away by itself when the person did not touch it. */
const ASK_SECONDS = 9;

/**
 * The small box under the like: a line, a short field and two buttons. It does not take the cursor (on a phone that
 * would open the keyboard over the video); it closes with Esc, with a tap outside while empty, and by itself.
 */
export function LikeCommentBox({ trackId, lessonId, reduced, onClose, onPublished, onWriting }: {
  trackId: string;
  lessonId: string;
  reduced: boolean;
  onClose: () => void;
  onPublished: (state: VideoLike) => void;
  onWriting?: (writing: boolean) => void;
}) {
  const { likes } = useLearnerDoor();
  const id = useId();
  const frame = useRef<HTMLDivElement>(null);
  const [text, setText] = useState('');
  const { busy, error, setError, send } = useSending(sayError);
  const [sent, setSent] = useState(false);
  const [touched, setTouched] = useState(false);
  const [focused, setFocused] = useState(false);
  const writing = focused || text.trim().length > 0;
  const close = useRef(onClose);
  close.current = onClose;

  // gone from the screen it is not being written in, even if it was touched on its way out
  useEffect(() => { onWriting?.(writing); return () => onWriting?.(false); }, [onWriting, writing]);
  // untouched, it leaves by itself; once the person reaches it, it waits for them
  useEffect(() => {
    if (touched || sent) return undefined;
    const timer = window.setTimeout(() => close.current(), ASK_SECONDS * 1000);
    return () => window.clearTimeout(timer);
  }, [touched, sent]);
  useEffect(() => {
    if (!sent) return undefined;
    const timer = window.setTimeout(() => close.current(), 1800);
    return () => window.clearTimeout(timer);
  }, [sent]);
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape' && !busy) close.current(); };
    const onDown = (event: PointerEvent) => {
      if (!frame.current?.contains(event.target as Node) && !text.trim() && !busy) close.current();
    };
    window.addEventListener('keydown', onKey);
    window.addEventListener('pointerdown', onDown);
    return () => { window.removeEventListener('keydown', onKey); window.removeEventListener('pointerdown', onDown); };
  }, [busy, sent, text]);

  const publish = async (event?: FormEvent) => {
    event?.preventDefault();
    const body = text.trim();
    if (!body || busy) return;
    await send(async () => {
      const saved = await likes.saveFeedback(trackId, lessonId, body);
      setSent(true);
      setText('');
      onPublished(saved);
    });
  };

  return (
    <motion.div
      animate={{ opacity: 1, y: 0, scale: 1 }}
      aria-labelledby={`${id}-title`}
      className="absolute top-full right-0 z-30 mt-2.5 w-[min(22rem,calc(100vw-2.5rem))] origin-top-right rounded-2xl bg-white p-4 text-left text-moss-762 shadow-[0_24px_48px_-18px_rgb(0_0_0/55%),0_0_0_1px_rgb(0_0_0/6%)]"
      exit={{ opacity: 0, y: reduced ? 0 : -4, scale: reduced ? 1 : 0.97, transition: { duration: 0.15 } }}
      initial={{ opacity: 0, y: reduced ? 0 : -6, scale: reduced ? 1 : 0.96 }}
      onFocusCapture={() => setTouched(true)}
      onPointerEnter={() => setTouched(true)}
      ref={frame}
      role="dialog"
      transition={{ duration: 0.28, ease: easeOut }}
    >
      <span aria-hidden="true" className="absolute -top-1.5 right-7 size-3 rotate-45 rounded-[2px] bg-white" />
      {sent
        ? <p className="m-0 flex items-center gap-2 text-[0.9375rem] font-bold" id={`${id}-title`} role="status">
            <span className="grid size-6 place-items-center rounded-full bg-action text-white"><Check aria-hidden="true" className="size-3.5" strokeWidth={3} /></span>
            Feedback enviado. Obrigado!
          </p>
        : <form className="grid gap-3" onSubmit={event => void publish(event)}>
            <div className="flex items-start gap-2">
              <div className="grid min-w-0 flex-1 gap-0.5">
                <p className="m-0 font-display text-base leading-snug font-extrabold" id={`${id}-title`}>Que bom que você gostou!</p>
                <p className="m-0 text-sm leading-snug font-medium text-moss-537">Quer contar o que achou do vídeo?</p>
              </div>
              <button aria-label="Fechar" className="-mt-1 -mr-1 grid size-9 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-moss-537 transition-colors hover:bg-black/5 hover:text-moss-762"
                onClick={onClose} type="button"><X aria-hidden="true" className="size-4.5" /></button>
            </div>
            <label className="sr-only" htmlFor={id}>Seu feedback sobre o vídeo</label>
            <textarea
              aria-describedby={error ? `${id}-error` : undefined} aria-invalid={error ? true : undefined}
              className="m-0 field-sizing-content max-h-40 min-h-[4.5rem] w-full resize-none rounded-xl border border-solid border-moss-105 bg-mist-17 px-3 py-2.5 text-[0.9375rem] leading-normal font-medium text-moss-762 transition-[border-color,background-color] duration-150 placeholder:text-moss-376 focus:border-moss-762 focus:bg-white aria-invalid:border-destructive"
              id={id} maxLength={MAXIMUM} onBlur={() => setFocused(false)} onChange={event => { setText(event.target.value); setError(''); setTouched(true); }}
              onFocus={() => setFocused(true)}
              onKeyDown={event => { if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) { event.preventDefault(); void publish(); } }}
              placeholder="Escreva aqui, se quiser" rows={2} value={text}
            />
            {error && <p className="m-0 text-sm font-semibold text-destructive" id={`${id}-error`} role="alert">{error}</p>}
            <div className="flex items-center justify-end gap-2">
              <button className="m-0 min-h-10 cursor-pointer rounded-xl border-0 bg-transparent px-3 text-sm font-bold text-moss-537 transition-colors hover:bg-black/5 hover:text-moss-762 disabled:opacity-60"
                disabled={busy} onClick={onClose} type="button">Agora não</button>
              <button className="m-0 min-h-10 cursor-pointer rounded-xl border-0 bg-action px-4 text-sm font-bold text-white transition-[background-color,transform] duration-150 hover:not-disabled:bg-action-deep active:not-disabled:scale-[0.97] disabled:cursor-default disabled:bg-moss-251"
                disabled={busy || text.trim().length === 0} type="submit">{busy ? 'Enviando…' : 'Enviar'}</button>
            </div>
          </form>}
    </motion.div>
  );
}
