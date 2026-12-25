import type { BuddyBrand } from '@/branding';
import { chosen } from '../assembly';
import { fixedColors } from './buddyColors';
import { paintFor } from '../light';
import { paintOrder, type Paint } from './paintOrder';
import type { HairColor, Outfit, SkinTone } from '../traits/choice';
import { fields, type Look } from '../traits/fields';

/** The colours of a character: the ones of the person, the ones of the company, and the ones that are always the same. */

/** The colour of each paint, in the order the vertices ask for them. */
export function colorsOf(look: Look, brand: BuddyBrand): string[] {
  const of = (field: 'iris' | 'lips' | 'frame' | 'metal' | 'ornamentColor' | 'cloth' | 'print' | 'trousers' | 'hat') => chosen(fields[field], look[field]).color;
  const skin = chosen(fields.skin as SkinTone[], look.skin);
  const hair = chosen(fields.hairColor as HairColor[], look.hairColor);
  const { uses } = chosen(fields.outfit as Outfit[], look.outfit);
  // the clothes that do not let the person pick a colour are the uniform: they are the company's
  const worn = (field: 'vest' | 'tie', own: string) => (uses.includes(field) ? chosen(fields[field], look[field]).color : undefined) ?? paintFor(own);
  const colors: Partial<Record<Paint, string>> = {
    ...fixedColors,
    skin: skin.color, blush: skin.blush, lip: of('lips') ?? skin.lip, freckle: skin.freckle, pale: skin.pale, birthmark: skin.birthmark, scar: skin.scar, hearing: skin.hearing,
    hair: hair.color, brow: hair.brow ?? hair.color, beard: hair.beard ?? hair.color, secondHair: chosen(fields.secondColor, look.secondColor).color,
    iris: of('iris'), frame: of('frame'), metal: of('metal'), band: of('ornamentColor'), ornament: of('ornamentColor'), cloth: of('cloth'), print: of('print'),
    vest: worn('vest', brand.primary), tie: worn('tie', brand.accent), jacket: paintFor(brand.primary), trousers: of('trousers'), hat: of('hat'),
  };
  return paintOrder.map(paint => colors[paint] ?? fixedColors.shirt);
}
