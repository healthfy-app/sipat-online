import { AnimatePresence, motion, useReducedMotion } from 'motion/react';
import type { ReactNode } from 'react';
import { easeOut } from '@/ui/motion';

/** What a row opens under itself, growing to the height of what it holds. `id` is what the button's aria-controls names. */
export function Expand({ id, open, children }: { id: string; open: boolean; children: ReactNode }) {
  const reduced = useReducedMotion();
  return <AnimatePresence initial={false}>
    {open && <motion.div animate={{ height: 'auto', opacity: 1 }} className="overflow-hidden" exit={{ height: 0, opacity: 0 }} id={id}
      initial={reduced ? false : { height: 0, opacity: 0 }} transition={{ duration: 0.3, ease: easeOut }}>
      {children}
    </motion.div>}
  </AnimatePresence>;
}
