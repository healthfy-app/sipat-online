import { Fragment, useEffect, useRef, useState, type ElementType, type ReactNode } from 'react';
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

/**
 * Marks each part of the page that is off the screen with data-away, so the page can stop what moves by itself there:
 * sixteen animations ran all the time, wherever the person was. The mark goes straight on the element, with no render.
 */
export function useAwayParts<T extends HTMLElement>() {
  const ref = useRef<T>(null);
  useEffect(() => {
    const node = ref.current;
    if (!node || typeof IntersectionObserver === 'undefined') return;
    const observer = new IntersectionObserver(entries => {
      entries.forEach(entry => entry.target.toggleAttribute('data-away', !entry.isIntersecting));
    }, { rootMargin: '200px 0px' });
    Array.from(node.children).forEach(part => observer.observe(part));
    return () => observer.disconnect();
  }, []);
  return ref;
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
      className={cn('motion-safe:translate-y-6 motion-safe:opacity-0 motion-safe:transition-[opacity,translate] motion-safe:duration-[900ms] motion-safe:ease-out',
        'data-[seen=true]:translate-y-0 data-[seen=true]:opacity-100', className)}>
      {children}
    </Tag>
  );
}

export interface Phrase { text: string; accent?: boolean }

/**
 * A heading whose words come up from under their own line, one after another: at once (the top of the page) or when it
 * comes into view. Screen readers get the whole sentence once.
 */
export function Words({ parts, accentClassName, delay = 0, step = 45, immediate = false }:
  { parts: Phrase[] | string; accentClassName?: string; delay?: number; step?: number; immediate?: boolean }) {
  const [ref, seen] = useSeen<HTMLSpanElement>();
  const go = immediate || seen;
  const list = typeof parts === 'string' ? [{ text: parts }] : parts;
  let index = 0;
  return (
    <span ref={ref}>
      <span className="sr-only">{list.map(part => part.text).join('')}</span>
      <span aria-hidden="true">
        {list.map((part, p) => (
          <span className={part.accent ? accentClassName : undefined} key={p}>
            {part.text.split(/(\s+)/).map((piece, w) => {
              if (!piece) return null;
              if (/^\s+$/.test(piece)) return <Fragment key={w}> </Fragment>;
              const at = index++;
              return (
                <span className="-my-[0.14em] inline-block overflow-hidden py-[0.14em] align-top" key={w}>
                  <span className={cn('inline-block', go ? 'motion-safe:animate-word' : 'motion-safe:translate-y-[110%]')}
                    style={go ? { animationDelay: `${delay + at * step}ms` } : undefined}>{piece}</span>
                </span>
              );
            })}
          </span>
        ))}
      </span>
    </span>
  );
}

/** A number that counts up from zero when it comes into view; the screen reader hears only the final number. */
export function CountUp({ to, prefix = '', suffix = '', duration = 1600 }: { to: number; prefix?: string; suffix?: string; duration?: number }) {
  const [ref, seen] = useSeen<HTMLSpanElement>();
  const [value, setValue] = useState(0);
  useEffect(() => {
    if (!seen) return;
    if (prefersLessMotion()) { setValue(to); return; }
    let frame = 0;
    const start = performance.now();
    const tick = (now: number) => {
      // the first frame can carry a time slightly before the start, which would count from below zero
      const progress = Math.min(1, Math.max(0, (now - start) / duration));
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
