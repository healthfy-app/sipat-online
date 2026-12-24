import { useEffect, useRef } from 'react';
import { animate } from 'motion/react';
import { prefersReducedMotion } from '@/games/gameKit';
import { whole } from '@/lib/format';
import { easeOut } from '@/ui/motion';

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
  // the format is read where the count writes, so that a new one each render does not restart it
  const formatting = useRef(format);
  useEffect(() => { formatting.current = format; });

  useEffect(() => {
    if (still || !node.current) { shown.current = value; return; }
    const element = node.current;
    const controls = animate(shown.current, value, {
      duration, delay, ease: easeOut,
      onUpdate: latest => { shown.current = latest; element.textContent = formatting.current(Math.round(latest)); },
    });
    return () => controls.stop();
  }, [value, duration, delay, still]);

  if (still) return <span className={className}>{format(value)}</span>;
  return <span className={className}>
    <span className="sr-only">{format(value)}</span>
    <span aria-hidden="true" ref={node}>{format(Math.round(shown.current))}</span>
  </span>;
}
