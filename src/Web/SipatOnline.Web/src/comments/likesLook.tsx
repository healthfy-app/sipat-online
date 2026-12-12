import { Play } from 'lucide-react';
import { motion, useReducedMotion } from 'motion/react';
import { createContext, useContext, useEffect, useRef, useState } from 'react';
import { cn } from '@/lib/utils';

export const heartRed = '#ff4d6d';
export const whole = (value: number) => value.toLocaleString('pt-BR');
export const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;

/**
 * The scroll of the lists inside the squares: a thin rounded bar in the green of the platform, stronger under the
 * pointer, never the browser's grey one (the standard properties where they exist, the webkit ones elsewhere).
 */
export const scroll = [
  'overflow-y-auto overscroll-contain [scrollbar-width:thin] [scrollbar-color:rgb(18_51_44/22%)_transparent] hover:[scrollbar-color:rgb(18_51_44/42%)_transparent]',
  '[&::-webkit-scrollbar]:w-1.5 [&::-webkit-scrollbar-track]:bg-transparent [&::-webkit-scrollbar-thumb]:rounded-full [&::-webkit-scrollbar-thumb]:bg-[rgb(18_51_44/22%)]',
  'hover:[&::-webkit-scrollbar-thumb]:bg-[rgb(18_51_44/42%)]',
].join(' ');

/** Gold, silver and bronze for the first three, as in the ranking. */
export const medals = ['bg-signal text-forest', 'bg-[#dfe6e3] text-foreground', 'bg-[#f1d9c2] text-[#6b3c12]'];

/** True where the words of many companies are together: each one then says which company it is from. */
export const ManyCompanies = createContext(false);

/** " · Aurora", where the words of many companies are together. */
export function From({ company }: { company: string }) {
  return useContext(ManyCompanies) && company ? <> · {company}</> : null;
}

/** The picture of a video; without one, a frame of the video itself (asked for only near the screen); else the mark of a video. */
export function Picture({ picture, frame, className }: { picture: string | null; frame: string | null; className?: string }) {
  const [broken, setBroken] = useState(false);
  const box = useRef<HTMLSpanElement>(null);
  const [near, setNear] = useState(false);
  useEffect(() => {
    const node = box.current;
    if (picture || !frame || !node) return undefined;
    if (typeof IntersectionObserver === 'undefined') { setNear(true); return undefined; }
    const observer = new IntersectionObserver(entries => { if (entries.some(entry => entry.isIntersecting)) { setNear(true); observer.disconnect(); } }, { rootMargin: '200px' });
    observer.observe(node);
    return () => observer.disconnect();
  }, [picture, frame]);
  return <span className={cn('relative block aspect-video overflow-hidden bg-forest', className)} ref={box}>
    {picture && !broken
      ? <img alt="" className="size-full object-cover" loading="lazy" onError={() => setBroken(true)} src={picture} />
      : frame && !broken
        ? near && <video aria-hidden="true" className="pointer-events-none size-full object-cover" muted onError={() => setBroken(true)} playsInline preload="metadata" src={`${frame}#t=1`} tabIndex={-1} />
        : <span aria-hidden="true" className="grid size-full place-items-center bg-[radial-gradient(circle_at_30%_20%,#1d4a3f,var(--color-forest-deep))] text-white/50"><Play className="size-6" /></span>}
  </span>;
}

/** The part of who watched that liked, as a thin bar that fills when it arrives. */
export function RateBar({ rate }: { rate: number }) {
  const reduced = useReducedMotion();
  return <span aria-hidden="true" className="block h-1.5 overflow-hidden rounded-full bg-muted">
    <motion.span animate={{ width: `${Math.max(rate, rate > 0 ? 3 : 0)}%` }} className="block h-full rounded-full bg-[linear-gradient(90deg,#ff8fa3,#ff4d6d)]"
      initial={reduced ? false : { width: 0 }} transition={{ duration: 0.9, delay: 0.2, ease: [0.16, 1, 0.3, 1] }} />
  </span>;
}
