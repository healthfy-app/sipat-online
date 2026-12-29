import { paintOrder, type Paint } from './paintOrder';

/**
 * What each paint is laid on. A shirt, a pair of jeans and a shoe of the same colour are told apart by how they take the
 * light and by what is seen of them up close (grain.ts). What is not here is smooth: a hard hat, a buckle, the frame of
 * the glasses. The skin says what it is by itself, vertex by vertex, and hair with no threads is coily (shaders.ts).
 */
export const stuffs = ['smooth', 'cloth', 'denim', 'leather', 'tape', 'rubber', 'hair', 'curls'] as const;

export type Stuff = (typeof stuffs)[number];

const madeOf: Partial<Record<Paint, Stuff>> = {
  vest: 'cloth', tie: 'cloth', jacket: 'cloth', shirt: 'cloth', trim: 'cloth', cloth: 'cloth', print: 'cloth', band: 'cloth', gauze: 'cloth', patch: 'cloth',
  trousers: 'denim',
  hair: 'hair', secondHair: 'hair', brow: 'hair', beard: 'hair', eye: 'rubber',
  shoe: 'leather', boot: 'leather', belt: 'leather', leather: 'leather', glove: 'leather',
  reflective: 'tape',
  sole: 'rubber', foam: 'rubber', rubber: 'rubber', plug: 'rubber', headphones: 'rubber', plaster: 'rubber',
};

/** The number of what each paint is laid on, in the order of paintOrder. */
export const stuffOf = paintOrder.map(paint => stuffs.indexOf(madeOf[paint] ?? 'smooth'));
