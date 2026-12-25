import { oldLook } from './oldLooks';
import { fields, marks, type Field, type Look } from './traits/fields';

/** Who has chosen nothing yet, and what each field starts from. */
export const plainLook: Look = {
  skin: '8', shape: 'suave', eyes: 'redondo', iris: 'castanha', brows: 'natural', nose: 'reto', mouth: 'leve', lips: 'nenhum', ears: 'media',
  hair: 'cortininha', hairColor: 'castanho', streak: 'nenhum', secondColor: 'mel', beard: 'sem',
  glasses: 'nenhum', frame: 'preta', earring: 'nenhum', metal: 'dourado', piercing: 'nenhum', band: 'nenhum', ornament: 'nenhum',
  ornamentColor: 'vermelho', hearing: 'nenhum', pencil: 'nenhum', plaster: 'nenhum', cloth: 'petroleo', print: 'creme',
  outfit: 'fabrica', vest: 'empresa', tie: 'empresa', trousers: 'jeans', hat: 'amarelo', marks: [],
};

/**
 * The name a look is kept by on the account: `v2-`, the marks of the face (each a bit) and, for each field in its order,
 * the place of what was chosen in its list, in base 36. One digit goes up to 36 choices: the hairs take two. A field that
 * enters later is one more digit at the end, and the names from before it are still read.
 */
const start = 'v2-';
const order = Object.keys(fields) as Field[];
const markDigits = 3;
const digitsOf = (field: Field) => (field === 'hair' ? 2 : 1);
const written = (value: number, digits: number) => value.toString(36).padStart(digits, '0');

export function nameOf(look: Look): string {
  const marked = marks.reduce((bits, mark, at) => (look.marks.includes(mark.id) ? bits | (1 << at) : bits), 0);
  const places = order.map(field => written(Math.max(0, fields[field].findIndex(choice => choice.id === look[field])), digitsOf(field)));
  return start + written(marked, markDigits) + places.join('');
}

/** The look of a name, of these or of the ones from before; null for a name that is neither. */
function lookOf(name: string): Look | null {
  if (!name.startsWith(start)) return oldLook(name, plainLook);
  if (!/^[0-9a-z]+$/.test(name.slice(start.length))) return null;
  let at = start.length;
  const next = (digits: number) => { const value = parseInt(name.slice(at, at + digits), 36); at += digits; return value; };
  const marked = next(markDigits);
  const look: Look = { ...plainLook, marks: marks.filter((_, place) => marked & (1 << place)).map(mark => mark.id) };
  // what this name does not say, or this version does not know, stays as in the plain look
  for (const field of order) look[field] = fields[field][next(digitsOf(field))]?.id ?? plainLook[field];
  return look;
}

export const findLook = (name: string | null | undefined): Look => (name ? lookOf(name) : null) ?? plainLook;

/** The same character with one thing changed. The hard hat comes and goes with the clothes of the factory. */
export function changeLook(look: Look, field: Field, choice: string): Look {
  const next = { ...look, [field]: choice };
  if (field !== 'outfit' || choice === look.outfit) return next;
  return { ...next, hat: choice === 'fabrica' ? (look.hat === 'nenhum' ? 'amarelo' : look.hat) : 'nenhum' };
}

/**
 * A character for who chose none, where one has to stand (the podium): one that is neither a man's nor a woman's, picked
 * by the name, so that the same person is always the same.
 */
export function standIn(name: string): Look {
  let hash = 7;
  for (const letter of name) hash = (hash * 31 + letter.charCodeAt(0)) >>> 0;
  const oneOf = (list: string[], turn: number) => list[Math.floor(hash / turn) % list.length];
  const outfit = oneOf(['fabrica', 'escritorio'], 1);
  return {
    ...changeLook(plainLook, 'outfit', outfit), skin: oneOf(['2', '4', '6', '8', '10', '12', '14'], 2),
    hair: oneOf(['cortininha', 'repicado', 'cacheado-curto', 'black'], 14), hairColor: oneOf(['preto', 'cafe', 'castanho', 'avela'], 56),
  };
}
