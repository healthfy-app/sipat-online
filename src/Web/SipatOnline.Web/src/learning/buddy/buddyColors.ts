import type { Paint } from './paintOrder';

/** What has the same colour on every character (paintOrder.ts): what a person or a company chooses is not here. */
export const fixedColors = {
  eye: '#191214', teeth: '#fffaf2', mole: '#3a2018',
  bead: '#e0a83c', crest: '#eef0ee',
  thinFrame: '#c9ccd2', goldFrame: '#d9b24c', greenLens: '#3b4a3a', darkFrame: '#1d1b20', darkLens: '#17151a', clearLens: '#cfe9f5',
  plug: '#2a2628', tube: '#eef3f6', coil: '#ffffff', coilRim: '#3a3438', patch: '#2b2530', plaster: '#e9b98c', gauze: '#f6dcc0',
  pencil: '#f2b632', wood: '#ecd2a8', lead: '#2b2b30', rubber: '#ec8f8a', headphones: '#2b2f38', muffs: '#f2a91f', foam: '#15171c', pollen: '#f7c948',
  trim: '#e0b04a', shirt: '#fbf5ea', shoe: '#5b3a26', sole: '#f3e6cf', belt: '#5a3a24', buckle: '#98a3a8', boot: '#434d53', reflective: '#f6f7f3', card: '#f7f5ee',
  glove: '#26292d', leather: '#d9a03c', bluePen: '#2f62ad', redPen: '#c8352e',
  fur: '#96663f', lightFur: '#c99b69', darkFur: '#7a5030', muzzle: '#6d4629',
} satisfies Partial<Record<Paint, string>>;

/** The mark of SIPAT Online on a character's hard hat (the one of public/favicon.svg): the gear, from its light to its dark, and the cross. */
export const sipatMark = { light: '#55d900', dark: '#00783c', cross: '#08783f' } as const;
