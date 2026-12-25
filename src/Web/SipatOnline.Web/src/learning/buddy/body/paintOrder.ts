/**
 * What a vertex of the library is painted with, by the number its file gives it: the place in this list. The files are
 * written with it (scripts/build-buddy-library.mjs): a new paint goes at the end, and nothing here changes place
 * (no mouth shows its teeth: theirs is a place that is kept).
 */
export const paintOrder = [
  // the person
  'eye', 'skin', 'blush', 'lip', 'teeth', 'iris', 'hair', 'secondHair', 'brow', 'beard',
  'freckle', 'mole', 'pale', 'birthmark', 'scar',
  // what is worn on the head
  'bead', 'band', 'ornament', 'metal', 'cloth', 'print', 'frame', 'hat', 'crest',
  'thinFrame', 'goldFrame', 'greenLens', 'darkFrame', 'darkLens', 'clearLens',
  'plug', 'hearing', 'tube', 'coil', 'coilRim', 'patch', 'plaster', 'gauze',
  'pencil', 'wood', 'lead', 'rubber', 'headphones', 'muffs', 'foam', 'pollen',
  // clothes
  'vest', 'tie', 'trousers', 'jacket', 'trim', 'shirt', 'shoe', 'sole', 'belt', 'buckle', 'boot', 'reflective', 'card',
  'glove', 'leather', 'bluePen', 'redPen',
] as const;

export type Paint = (typeof paintOrder)[number];
