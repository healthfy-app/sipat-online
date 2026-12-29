/**
 * Movement shared by the screens, as classes. Everything here stays still where movement is not welcome
 * (`motion-safe`), showing the content as it is.
 */

/** The curve of `ease-out` (see motion.css) for what React's motion moves. */
export const easeOut: [number, number, number, number] = [0.16, 1, 0.3, 1];

/** The blocks of a page arrive one after the other, a little apart. */
export const pageArrival = [
  'motion-safe:*:animate-arrive',
  '*:nth-2:[animation-delay:50ms]', '*:nth-3:[animation-delay:100ms]', '*:nth-4:[animation-delay:150ms]',
  '*:nth-5:[animation-delay:200ms]', '*:nth-[n+6]:[animation-delay:250ms]',
].join(' ');

/** The items of a list, a grid or a table arrive in a cascade: the first ones a step apart, the rest together. */
export const cascade = [
  'motion-safe:*:animate-arrive',
  '*:nth-2:[animation-delay:35ms]', '*:nth-3:[animation-delay:70ms]', '*:nth-4:[animation-delay:105ms]', '*:nth-5:[animation-delay:140ms]',
  '*:nth-6:[animation-delay:175ms]', '*:nth-7:[animation-delay:210ms]', '*:nth-8:[animation-delay:245ms]', '*:nth-9:[animation-delay:280ms]',
  '*:nth-10:[animation-delay:315ms]', '*:nth-[n+11]:[animation-delay:350ms]',
].join(' ');

/**
 * What stays on the screen while a newer answer is on its way fades a little, and only when the wait is long enough to be
 * seen: a quick answer changes the screen without it ever blinking.
 */
export const whileBehind = (behind: boolean) => (behind ? 'opacity-55 transition-opacity delay-200 duration-200' : 'transition-opacity duration-150');

/** A card that can be opened lifts a little under the pointer. */
export const lift = 'transition-[translate,box-shadow] duration-200 ease-out motion-safe:hover:-translate-y-0.5 hover:shadow-card-hover';
