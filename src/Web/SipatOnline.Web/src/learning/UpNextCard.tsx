import { Gamepad2, Play, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { cn } from '@/lib/utils';

const RADIUS = 22;
const CIRCUMFERENCE = 2 * Math.PI * RADIUS;

// phone (max-[561px]): the card spans the bottom of the video
const card = 'absolute right-4 bottom-17 z-5 flex w-[min(23rem,calc(100%-2rem))] items-center gap-3.5 rounded-[0.875rem] border border-solid border-white/12 bg-[rgb(12_20_17/82%)] px-4 py-3.5 text-white opacity-100 shadow-[0_18px_40px_rgb(0_0_0/35%)] backdrop-blur-[10px] '
  + '[transform:translateY(0)] transition-[opacity,transform] duration-240 ease-[cubic-bezier(0.23,1,0.32,1)] starting:opacity-0 motion-safe:starting:[transform:translateY(10px)] '
  + 'motion-reduce:[transform:none] motion-reduce:transition-[opacity] motion-reduce:duration-200 motion-reduce:ease-[ease] max-[561px]:right-2 max-[561px]:bottom-13 max-[561px]:left-2 max-[561px]:w-auto max-[561px]:gap-2.5 max-[561px]:px-3 max-[561px]:py-2.5';
// the "!" beats the participant's "font: inherit" on every button
const action = 'inline-flex min-h-8 cursor-pointer items-center gap-1 rounded-[0.5rem] px-3 py-0 [font:inherit] text-[0.8125rem]! font-bold! transition-[transform,background-color] [transition-duration:140ms,150ms] [transition-timing-function:ease-out,ease] active:scale-[0.97] [&_svg]:size-[0.9rem]';

/**
 * The card over the finished video, as on Netflix: the title of what comes next in the day, a video or a game, and a
 * ring that closes while it counts down; when it closes that starts. "Assistir agora" ("Jogar agora" for a game) skips
 * the wait, "Cancelar" (or Esc) stays here.
 */
export default function UpNextCard({ title, kind = 'video', seconds = 8, onPlay, onCancel }: {
  title: string;
  /** What comes next: it names the card and picks the mark inside the ring. */
  kind?: 'video' | 'game';
  seconds?: number;
  onPlay: () => void;
  onCancel: () => void;
}) {
  const [left, setLeft] = useState(seconds);
  const playRef = useRef(onPlay);
  const cancelRef = useRef(onCancel);
  playRef.current = onPlay;
  cancelRef.current = onCancel;

  useEffect(() => {
    const endsAt = Date.now() + seconds * 1000;
    const timer = window.setInterval(() => {
      const remaining = Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
      setLeft(remaining);
      if (remaining === 0) { window.clearInterval(timer); playRef.current(); }
    }, 200);
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') cancelRef.current(); };
    window.addEventListener('keydown', onKey);
    return () => { window.clearInterval(timer); window.removeEventListener('keydown', onKey); };
  }, [seconds]);

  const game = kind === 'game';
  const what = game ? 'Próximo jogo' : 'Próximo vídeo';
  const now = game ? 'Jogar agora' : 'Assistir agora';
  return <aside aria-label={what} className={card} role="dialog">
    <button aria-label={`${now}: ${title}`} className="relative grid size-13 flex-none cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-white transition-[transform] duration-140 ease-[ease-out] active:scale-[0.94] max-[561px]:size-11" onClick={onPlay} type="button">
      {/* the ring only: the mark inside it is an svg too, and keeps its own size and direction */}
      <svg aria-hidden="true" className="absolute inset-0 size-full -rotate-90" viewBox="0 0 52 52">
        <circle className="fill-[rgb(255_255_255/10%)] stroke-[rgb(255_255_255/22%)] stroke-3" cx="26" cy="26" r={RADIUS} />
        <circle className="animate-up-next-fill fill-none stroke-white stroke-3 [stroke-dashoffset:var(--up-next-length)] [stroke-linecap:round]" cx="26" cy="26" r={RADIUS}
          style={{ strokeDasharray: CIRCUMFERENCE, animationDuration: `${seconds}s`, ['--up-next-length' as string]: CIRCUMFERENCE }} />
      </svg>
      {game ? <Gamepad2 aria-hidden="true" className="relative size-6" /> : <Play aria-hidden="true" className="relative ml-0.5 size-5 fill-current" />}
    </button>
    <div className="grid min-w-0 gap-[0.2rem]">
      <span className="text-[0.75rem] tabular-nums text-white/72" aria-live="polite">{what} em {left}s</span>
      <strong className="truncate text-[0.9375rem] leading-[1.25] max-[561px]:text-sm">{title}</strong>
      <div className="mt-[0.35rem] flex gap-2">
        <button className={cn(action, 'border-0 bg-white text-[rgb(12_20_17)] pointer-fine:hover:bg-white/88')} onClick={onPlay} type="button">{now}</button>
        <button className={cn(action, 'border border-solid border-white/28 bg-transparent text-white pointer-fine:hover:bg-white/10')} onClick={onCancel} type="button"><X aria-hidden="true" />Cancelar</button>
      </div>
    </div>
  </aside>;
}
