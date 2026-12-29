import type { Choice } from './choice';
import { cloths, frames, hats, metals, ornamentColors, prints, ties, trousers, vests } from './clothColors';
import { beards, brows, ears, eyes, marks, mouths, noses, shapes } from './face';
import { hairColors, irises, lipsticks, streaks } from './hairColors';
import { hairs } from './hairs';
import { outfits } from './outfits';
import { skins } from './skinColors';
import { bands, earrings, glasses, hearing, ornaments, pencils, piercings, plasters } from './worn';

/**
 * Everything a person chooses for the character, one of each. The order here is the order of the name a look is kept by
 * (look.ts): a new field goes at the end.
 */
export const fields = {
  skin: skins, shape: shapes, eyes, iris: irises, brows, nose: noses, mouth: mouths, lips: lipsticks, ears,
  hair: hairs, hairColor: hairColors, streak: streaks, secondColor: hairColors, beard: beards,
  glasses, frame: frames, earring: earrings, metal: metals, piercing: piercings, band: bands, ornament: ornaments,
  ornamentColor: ornamentColors, hearing, pencil: pencils, plaster: plasters, cloth: cloths, print: prints,
  outfit: outfits, vest: vests, tie: ties, trousers, hat: hats,
} satisfies Record<string, Choice[]>;

export type Field = keyof typeof fields;

/** A character: one choice of each field, and the marks of the face, which may be several. */
export type Look = Record<Field, string> & { marks: string[] };

export { marks };
