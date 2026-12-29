import { hairs } from './traits/hairs';
import type { Choice, Eyes, FaceShape, Hair, Outfit, Side, Worn } from './traits/choice';
import { fields, type Field, type Look } from './traits/fields';

/**
 * Which pieces of the library make a character. What covers hides what is under it: the hard hat and a cloth hide what is
 * worn on the hair, and long hair hides the ears and what hangs on them.
 */

const nothing = 'nenhum';

/** One file of the library and the pieces taken from it; all of them, when it does not say which. */
interface Parcel { file: string; names?: string[] }

export interface Assembly {
  parcels: Parcel[];
  /** the shape of the face: the file of what it is apart from the plain one, and how much further out the ears are */
  shape: string | null;
  sideways: number;
  /** how low the lids already are on these eyes */
  lid: number;
  /** the hair and the beard that are painted on the skin, and not made of locks */
  painted: { hair: string; beard: string };
  hatted: boolean;
  /** nothing covers the top of the head */
  bare: boolean;
  /** which of the four ways the hair is being pressed down, and where its second colour is; -1 for none */
  grip: number;
  streak: number;
}

/** What was chosen of a field, with what its list says of it. */
export const chosen = <Kind extends Choice>(list: Kind[], id: string): Kind => list.find(choice => choice.id === id) ?? list[0];

const worn = (look: Look, field: Field) => chosen(fields[field] as Worn[], look[field]);
const hairOf = (look: Look): Hair => chosen(hairs, look.hair);
const earsOf = (look: Look): Side[] => hairOf(look).ears ?? [-1, 1];

/** What keeps this from being seen now: the hard hat, a cloth on the head, or the hair over the ears; null when it is in sight. */
export function coverOf(look: Look, field: Field): 'hat' | 'cloth' | 'hair' | null {
  if (field === 'band' || field === 'ornament') return look.hat !== nothing ? 'hat' : hairOf(look).covers ? 'cloth' : null;
  if (field === 'ears' || field === 'earring' || field === 'hearing' || field === 'pencil') return earsOf(look).length === 0 ? 'hair' : null;
  return null;
}
const covered = (look: Look, field: Field) => coverOf(look, field) !== null;

/** Whether changing this changes anything on this character: the colour of a frame does not, with no glasses on. */
export function matters(look: Look, field: Field): boolean {
  const cloth = !!hairOf(look).covers;
  switch (field) {
    case 'streak': return !cloth;
    case 'secondColor': return !cloth && look.streak !== nothing;
    case 'frame': case 'metal': case 'ornamentColor': case 'cloth': case 'print': case 'vest': case 'tie': case 'trousers': {
      const wearing = (['glasses', 'earring', 'piercing', 'band', 'ornament'] as const).filter(item => !covered(look, item)).flatMap(item => worn(look, item).uses ?? []);
      return [...hairOf(look).uses ?? [], ...chosen(fields.outfit as Outfit[], look.outfit).uses, ...wearing].includes(field);
    }
    default: return true;
  }
}

/** What is worn on the head and is in sight, by the file it comes in: of anybody, of this nose, of this hair, or of its own. */
function wornOf(look: Look, sides: string[]) {
  const base: string[] = [], nose: string[] = [], extras: string[] = [], own: Parcel[] = [];
  for (const field of ['glasses', 'earring', 'piercing', 'band', 'ornament', 'hearing', 'pencil', 'plaster'] as const) {
    const { id, fits } = worn(look, field);
    if (!fits || covered(look, field)) continue;
    if (fits === 'hair') extras.push(id);
    else if (fits === 'nose') nose.push(id);
    else if (fits === 'side') base.push(...sides.map(side => `${id}/${side}`));
    // under long hair the temples of the glasses are out of sight
    else if (fits === 'temples') own.push({ file: `glasses-${id}`, names: ['front', ...sides] });
    else base.push(id);
  }
  return { base, nose, extras, own };
}

/** The files a look is made of, whole or in part, before what is worn on it. */
function bodyOf(look: Look, sides: string[], hidesEars: boolean): Parcel[] {
  const parcels: Parcel[] = (['eyes', 'mouth', 'outfit'] as const).map(field => ({ file: `${field}-${look[field]}` }));
  if (look.brows !== 'sem') parcels.push({ file: `brows-${look.brows}` });
  if (look.beard !== 'sem') parcels.push({ file: `beard-${look.beard}` });
  if (look.hair !== 'careca') parcels.push({ file: `hair-${look.hair}` });
  if (look.marks.length) parcels.push({ file: 'marks', names: look.marks });
  if (sides.length && !hidesEars) parcels.push({ file: `ears-${look.ears}`, names: sides });
  return parcels;
}

export function assemble(look: Look): Assembly {
  const sides = earsOf(look).map(String);
  const hatted = look.hat !== nothing;
  const band = covered(look, 'band') ? undefined : worn(look, 'band');
  const { base, nose, extras, own } = wornOf(look, sides);
  const shape = chosen(fields.shape as FaceShape[], look.shape);
  return {
    parcels: [
      { file: 'base', names: ['skin', 'hands', ...(hatted ? ['hat'] : []), ...base] }, { file: `nose-${look.nose}`, names: ['nose', ...nose] },
      ...bodyOf(look, sides, !!band?.hidesEars), ...own, ...(extras.length ? [{ file: `extras-${look.hair}`, names: extras }] : []),
    ],
    hatted,
    bare: !!hairOf(look).bare && !hatted,
    shape: shape.id === 'suave' ? null : `shape-${shape.id}`,
    sideways: shape.sideways ?? 0,
    lid: chosen(fields.eyes as Eyes[], look.eyes).lid ?? 0,
    painted: { hair: `hair-${look.hair}`, beard: `beard-${look.beard}` },
    grip: band?.grip ?? -1,
    streak: hairOf(look).covers ? -1 : fields.streak.findIndex(streak => streak.id === look.streak) - 1,
  };
}
