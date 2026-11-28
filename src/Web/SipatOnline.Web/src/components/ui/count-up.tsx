import { useEffect, useRef } from 'react';
import { animate } from 'motion/react';
import { prefersReducedMotion } from '@/games/gameKit';

const whole = (value: number) => value.toLocaleString('pt-BR');

/**
 * A number that runs up to its value (and from the old value to the new one when it changes). With reduced motion, and
 * for screen readers, it is simply the number.
 */
export function CountUp({ value, duration = 0.9, delay = 0, format = whole, className }: {
  value: number; duration?: number; delay?: number; format?: (value: number) => string; className?: string;
}) {
  const node = useRef<HTMLSpanElement>(null);
  const shown = useRef(0);
  const still = prefersReducedMotion();

  useEffect(() => {
    if (still || !node.current) { shown.current = value; return; }
    const element = node.current;
    const controls = animate(shown.current, value, {
      duration, delay, ease: [0.16, 1, 0.3, 1],
      onUpdate: latest => { shown.current = latest; element.textContent = format(Math.round(latest)); },
    });
    return () => controls.stop();
    // the format is a pure function of the number: a new one each render must not restart the count
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value, duration, delay, still]);

  if (still) return <span className={className}>{format(value)}</span>;
  return <span className={className}>
    <span className="sr-only">{format(value)}</span>
    <span aria-hidden="true" ref={node}>{format(Math.round(shown.current))}</span>
  </span>;
}
