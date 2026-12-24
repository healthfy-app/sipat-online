import type { Variants } from 'motion/react';
import { easeOut } from '@/ui/motion';

export const rise: Variants = {
  hidden: { opacity: 0, y: 14 },
  shown: { opacity: 1, y: 0, transition: { duration: 0.5, ease: easeOut } },
};
