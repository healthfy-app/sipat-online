import type { Field } from './traits/fields';

/** How a character is seen in a picture (see photographer.ts). The measures are in metres of the library. */
export interface Shot {
  /** the side it shows, in degrees */
  turn: number;
  /** the point of the character that is in the middle of the picture, as it is before it turns */
  middle: [across: number, up: number, near: number];
  /** how much of it fits from top to bottom */
  tall: number;
}

/** The whole person, on each step of the podium, with the feet on it: the ones on the sides turn a little to the one in the middle. */
export const podium: Record<1 | 2 | 3, Shot> = {
  1: { turn: 0, middle: [0, 1.27, 0], tall: 2.56 },
  2: { turn: 16, middle: [0, 1.27, 0], tall: 2.56 },
  3: { turn: -16, middle: [0, 1.27, 0], tall: 2.56 },
};

/** From the waist up, the face and the logo on the chest: the characters that are already made, side by side. */
export const bust: Shot = { turn: -14, middle: [0, 1.54, 0], tall: 1.88 };

const face: Shot = { turn: -14, middle: [0, 1.62, 0], tall: 1.34 };
const top: Shot = { turn: -30, middle: [0, 1.74, 0], tall: 1.46 };

/** For each thing to choose that is seen in a picture, where the camera looks. */
export const closeUps = {
  skin: face,
  marks: { turn: -14, middle: [0, 1.58, 0.3], tall: 0.9 },
  shape: { turn: -16, middle: [0, 1.64, 0], tall: 1.16 },
  ears: { turn: -64, middle: [0.4, 1.58, 0.05], tall: 0.74 },
  eyes: { turn: -10, middle: [0, 1.62, 0.4], tall: 0.8 },
  brows: { turn: -10, middle: [0, 1.7, 0.4], tall: 0.8 },
  nose: { turn: -36, middle: [0, 1.54, 0.47], tall: 0.42 },
  mouth: { turn: -12, middle: [0, 1.42, 0.4], tall: 0.62 },
  hair: { turn: -24, middle: [0, 1.82, 0], tall: 1.78 },
  streak: { turn: -24, middle: [0, 1.82, 0], tall: 1.78 },
  beard: { turn: -24, middle: [0, 1.45, 0.1], tall: 1.02 },
  glasses: { turn: -24, middle: [0, 1.61, 0.2], tall: 0.96 },
  earring: { turn: -58, middle: [0.46, 1.42, 0], tall: 0.52 },
  piercing: { turn: -18, middle: [0, 1.5, 0.46], tall: 0.36 },
  band: top,
  ornament: top,
  hearing: { turn: -92, middle: [0.4, 1.62, -0.04], tall: 0.62 },
  pencil: { turn: -72, middle: [0.3, 1.62, 0.1], tall: 0.86 },
  plaster: { turn: -14, middle: [0, 1.6, 0.3], tall: 0.9 },
  outfit: { turn: -20, middle: [0, 1.18, 0], tall: 2.62 },
} satisfies Partial<Record<Field | 'marks', Shot>>;

/** What is chosen by looking at the character with it on; the rest is a colour. */
export type PicturedField = keyof typeof closeUps;
