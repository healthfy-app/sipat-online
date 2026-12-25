import { coverOf } from '@/learning/buddy/assembly';
import { changeLook } from '@/learning/buddy/look';
import type { Look } from '@/learning/buddy/traits/fields';
import type { Chosen } from './subjects';

const noGlasses: Chosen[] = ['shape', 'ears', 'eyes', 'brows', 'nose', 'marks', 'pencil'];
const noHair: Chosen[] = ['shape', 'ears'];

/** The person as they are seen while they choose the face: the hard hat would hide the hair. */
export const bareheaded = (look: Look): Look => ({ ...look, hat: 'nenhum' });

/** The person with one more thing on, and without what would hide it: nobody chooses ears looking at long hair. */
export function trying(look: Look, field: Chosen, id: string): Look {
  const bare = bareheaded(look);
  if (noGlasses.includes(field)) bare.glasses = 'nenhum';
  if (noHair.includes(field)) bare.hair = 'raspado';
  if (field === 'marks') return { ...bare, marks: [id] };
  const tried = changeLook(bare, field, id);
  return coverOf(tried, field) ? { ...tried, hair: 'social' } : tried;
}
