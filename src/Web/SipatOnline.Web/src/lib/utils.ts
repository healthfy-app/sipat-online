import { clsx, type ClassValue } from 'clsx';
import { extendTailwindMerge } from 'tailwind-merge';

/** The names of our theme that would pass for colours, and leave when a colour comes: a picture and the shadows. */
const merge = extendTailwindMerge({
  extend: {
    theme: { shadow: ['card', 'card-hover', 'panel', 'overlay'] },
    classGroups: { 'bg-image': [{ bg: ['select-arrow'] }] },
  },
});

/** Joins the classes that apply; between two that say the same thing, the last one stays. */
export function cn(...inputs: ClassValue[]) {
  return merge(clsx(inputs));
}
