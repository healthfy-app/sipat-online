/** The paints of the pieces: from the name the source gives each one to its number in the library (paintOrder.ts). */
import { paintOrder } from '../../src/learning/buddy/paintOrder.ts';

const ours = {
  olho: 'eye', pele: 'skin', rubor: 'blush', labio: 'lip', cabelo: 'hair', cabelo2: 'secondHair', sobrancelha: 'brow', barba: 'beard',
  sarda: 'freckle', despigmentada: 'pale', nascenca: 'birthmark', cicatriz: 'scar', iris: 'iris',
  conta: 'bead', faixa: 'band', enfeite: 'ornament', metal: 'metal', pano: 'cloth', estampa: 'print', oculos: 'frame', capacete: 'hat', crista: 'crest', aparelho: 'hearing',
  colete: 'vest', gravata: 'tie', calca: 'trousers', jaqueta: 'jacket', friso: 'trim', camisa: 'shirt', sapato: 'shoe', sola: 'sole', cinto: 'belt', fivela: 'buckle',
  bota: 'boot', refletivo: 'reflective', cracha: 'card',
  // the source calls these by their colour: here each has the name of what it is
  '#fffaf2': 'teeth', '#3a2018': 'mole', '#c9ccd2': 'thinFrame', '#d9b24c': 'goldFrame', '#3b4a3a': 'greenLens', '#1d1b20': 'darkFrame', '#17151a': 'darkLens',
  '#cfe9f5': 'clearLens', '#2a2628': 'plug', '#eef3f6': 'tube', '#ffffff': 'coil', '#3a3438': 'coilRim', '#2b2530': 'patch', '#e9b98c': 'plaster', '#f6dcc0': 'gauze',
  '#f2b632': 'pencil', '#ecd2a8': 'wood', '#2b2b30': 'lead', '#ec8f8a': 'rubber', '#2b2f38': 'headphones', '#f2a91f': 'muffs', '#15171c': 'foam', '#f7c948': 'pollen',
  '#26292d': 'glove', '#d9a03c': 'leather', '#3880C3': 'bluePen', '#ED1F24': 'redPen', '#96663f': 'fur', '#c99b69': 'lightFur', '#7a5030': 'darkFur', '#6d4629': 'muzzle',
};

/** The number of a paint of the source, by its place there; -1 for one the library has no use for. */
export const numbersOf = sourcePaints => sourcePaints.map(name => paintOrder.indexOf(ours[name]));

export const paintNumber = name => paintOrder.indexOf(name);

/** A piece in the numbers of the library. */
export function repaint(piece, numbers, name) {
  const paint = Uint8Array.from(piece.paint);
  for (const vertex of new Set(piece.index)) for (const place of [vertex * 4, vertex * 4 + 1]) {
    // the second paint of who takes none of it does not matter
    if (place % 4 && paint[vertex * 4 + 3] === 0) { paint[place] = paint[vertex * 4]; continue; }
    const number = numbers[piece.paint[place]];
    if (number < 0) throw new Error(`${name}: painted with something the library does not know`);
    paint[place] = number;
  }
  return { ...piece, paint };
}
