/** What this device can do, and what its owner asked of it. */

/** it draws in 3D */
export const draws3d = () => typeof window !== 'undefined' && 'WebGL2RenderingContext' in window;

/** it has little memory, as the simplest phones: there the characters have fewer triangles (not every browser says it) */
export const isModest = () => ((navigator as Navigator & { deviceMemory?: number }).deviceMemory ?? 8) <= 4;

/**
 * How a drawing that is kept is asked for: in the memory of the page. What the graphics card keeps goes with it, and a
 * phone takes the card away from a page nobody is looking at.
 */
export const keptDrawing: CanvasRenderingContext2DSettings = { willReadFrequently: true };

/** who asked to save data only gets the characters that are the reason of the page */
export const savesData = () => Boolean((navigator as Navigator & { connection?: { saveData?: boolean } }).connection?.saveData);
