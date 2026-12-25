import { chosen } from './assembly';
import { fields, type Field, type Look } from './traits/fields';

/**
 * A whole person drawn by lot, in a way that goes together: an ornament only now and then, the hair almost always of a
 * colour hair has, wrinkles with grey hair. The clothes stay: they are of the work, not of the lot.
 */

/** how often each thing that can be left out is there */
const sometimes: Partial<Record<Field, number>> = {
  lips: 0.25, streak: 0.15, beard: 0.35, glasses: 0.3, earring: 0.3, hearing: 0.04, pencil: 0.03, piercing: 0.07, plaster: 0.02, band: 0.1, ornament: 0.08,
};
/** what comes ten times less than the rest of its list */
const rare: Partial<Record<Field, string[]>> = {
  eyes: ['dormindo', 'sorrindo'], brows: ['decidida', 'junta', 'falhada', 'sem'], ears: ['abano'],
  glasses: ['tapa-olho', 'protecao', 'escuros', 'aviador'], iris: ['ambar', 'verde', 'oliva', 'azul', 'azul-clara', 'cinza'],
  beard: ['trancada', 'duas-trancas', 'mosqueteiro', 'costeletas', 'guidao', 'ferradura', 'longa'],
};
const marked = {
  sardas: 0.12, 'sardas-muitas': 0.04, 'pinta-boca': 0.06, 'pinta-olho': 0.05, covinhas: 0.12, olheiras: 0.05, vitiligo: 0.03, nascenca: 0.02, cicatriz: 0.03, espinhas: 0.03,
};
const without = ['nenhum', 'sem'];
const stays: Field[] = ['outfit', 'vest', 'tie', 'trousers', 'hat'];

const happens = (chance: number) => Math.random() < chance;
function oneOf(list: string[], chanceOf: (id: string) => number = () => 1): string {
  let left = Math.random() * list.reduce((sum, id) => sum + chanceOf(id), 0);
  return list.find(id => { left -= chanceOf(id); return left < 0; }) ?? list[list.length - 1];
}

function pick(field: Field): string {
  const ids = fields[field].map(choice => choice.id);
  const chance = sometimes[field];
  const none = ids.find(id => without.includes(id));
  if (chance !== undefined && none && !happens(chance)) return none;
  return oneOf(chance === undefined ? ids : ids.filter(id => id !== none), id => (rare[field]?.includes(id) ? 0.1 : 1));
}

function hairColor(): string {
  const group = happens(0.76) ? 'natural' : happens(0.58) ? 'grisalho' : 'fantasia';
  return oneOf(fields.hairColor.filter(color => color.group === group).map(color => color.id));
}

export function randomLook(look: Look): Look {
  const next = { ...look };
  for (const field of Object.keys(fields) as Field[]) if (!stays.includes(field)) next[field] = field === 'hairColor' ? hairColor() : pick(field);
  // a cloth on one head in sixteen, and not on one in eleven
  if (chosen(fields.hair, next.hair).covers && happens(0.6)) next.hair = pick('hair');
  if (chosen(fields.hair, next.hair).covers || next.lips !== 'nenhum') next.beard = 'sem';
  next.marks = Object.entries(marked).filter(([, chance]) => happens(chance)).map(([mark]) => mark);
  if (chosen(fields.hairColor, next.hairColor).group === 'grisalho' && happens(0.75)) next.marks.push('rugas');
  return next;
}
