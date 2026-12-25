/** What this device can do, and what its owner asked of it. */

/** it draws in 3D */
export const draws3d = () => typeof window !== 'undefined' && 'WebGL2RenderingContext' in window;

/** who asked for less motion gets the character standing still */
export const wantsCalm = () => typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

/** who asked to save data only gets the characters that are the reason of the page */
export const savesData = () => Boolean((navigator as Navigator & { connection?: { saveData?: boolean } }).connection?.saveData);
