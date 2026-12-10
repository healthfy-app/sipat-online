import { useEffect, useRef, useState, type ElementType, type ReactNode } from 'react';
import { cn } from './cn';

/** Whether the person asked the system for less motion: then everything that moves stands still, fully shown. */
export const prefersLessMotion = () =>
  typeof window !== 'undefined' && typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

/** Scrolls to a part of the page, gently unless the person asked for less motion. */
export function scrollToPart(id: string) {
  document.getElementById(id)?.scrollIntoView({ behavior: prefersLessMotion() ? 'auto' : 'smooth', block: 'start' });
}

/** Turns true the first time the element comes into view, and stays true. Without IntersectionObserver it starts true. */
export function useSeen<T extends Element>(rootMargin = '0px 0px -10% 0px') {
  const ref = useRef<T>(null);
  const [seen, setSeen] = useState(false);
  useEffect(() => {
    const node = ref.current;
    if (!node || typeof IntersectionObserver === 'undefined') { setSeen(true); return; }
    const observer = new IntersectionObserver(entries => {
      if (entries.some(entry => entry.isIntersecting)) { setSeen(true); observer.disconnect(); }
    }, { rootMargin });
    observer.observe(node);
    return () => observer.disconnect();
  }, [rootMargin]);
  return [ref, seen] as const;
}

/** Whether the element is on the screen now: what plays by itself plays only while it can be seen. */
export function useOnScreen<T extends Element>() {
  const ref = useRef<T>(null);
  const [onScreen, setOnScreen] = useState(false);
  useEffect(() => {
    const node = ref.current;
    if (!node || typeof IntersectionObserver === 'undefined') { setOnScreen(true); return; }
    const observer = new IntersectionObserver(entries => setOnScreen(entries.some(entry => entry.isIntersecting)));
    observer.observe(node);
    return () => observer.disconnect();
  }, []);
  return [ref, onScreen] as const;
}

/** A step that moves on by itself every so often while it plays; with less motion it stays where it is. */
export function useCycle(count: number, every: number, playing: boolean) {
  const [step, setStep] = useState(0);
  useEffect(() => {
    if (!playing || prefersLessMotion()) return;
    const timer = window.setInterval(() => setStep(current => (current + 1) % count), every);
    return () => window.clearInterval(timer);
  }, [count, every, playing]);
  return step;
}

/** Comes up into place as it enters the screen; a delay lets a row of them arrive one after another. */
export function Reveal({ children, className, delay = 0, as }: { children: ReactNode; className?: string; delay?: number; as?: ElementType }) {
  const Tag = as ?? 'div';
  const [ref, seen] = useSeen<HTMLElement>();
  return (
    <Tag ref={ref} data-seen={seen} style={delay ? { transitionDelay: `${delay}ms` } : undefined}
      className={cn('motion-safe:translate-y-3 motion-safe:opacity-0 motion-safe:transition-[opacity,translate] motion-safe:duration-700 motion-safe:ease-out',
        'data-[seen=true]:translate-y-0 data-[seen=true]:opacity-100', className)}>
      {children}
    </Tag>
  );
}

export interface Phrase { text: string; accent?: boolean }

/**
 * A heading's text, whole and still. The words used to rise one by one and the end to change colour, and both read as a
 * template; the parts stay so a heading can still be written in pieces.
 */
export function Words({ parts }: { parts: Phrase[] | string; accentClassName?: string; delay?: number; step?: number; immediate?: boolean }) {
  return <>{typeof parts === 'string' ? parts : parts.map(part => part.text).join('')}</>;
}

/** A number that counts up from zero when it comes into view; the screen reader hears only the final number. */
export function CountUp({ to, prefix = '', suffix = '', duration = 1600 }: { to: number; prefix?: string; suffix?: string; duration?: number }) {
  const [ref, seen] = useSeen<HTMLSpanElement>();
  // with less motion the number is simply there, from the first paint: it never waits for the screen to see it
  const [value, setValue] = useState(() => (prefersLessMotion() ? to : 0));
  useEffect(() => {
    if (!seen) return;
    if (prefersLessMotion()) { setValue(to); return; }
    let frame = 0;
    const start = performance.now();
    const tick = (now: number) => {
      const progress = Math.min(1, (now - start) / duration);
      setValue(Math.round(to * (1 - Math.pow(1 - progress, 4))));
      if (progress < 1) frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [seen, to, duration]);
  const text = (amount: number) => `${prefix}${amount.toLocaleString('pt-BR')}${suffix}`;
  return (
    <span ref={ref}>
      <span className="sr-only">{text(to)}</span>
      <span aria-hidden="true" className="tabular-nums">{text(value)}</span>
    </span>
  );
}
