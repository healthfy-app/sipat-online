import { hairColors, skinColors } from './buddyColors';

/**
 * The characters of the library, all made in Blender on one rig and with the same ten animations: five heads, five
 * skin tones and two uniforms. A look is named `<head>-<uniform>-<tone>`, and its character is put together from the
 * parts in ./library (see partsOf). Its hair is the one its tone was drawn with, unless the person chose another: then
 * the name goes on, `<head>-<uniform>-<tone>-cabelo-<hair>`.
 */
export type BuddyBody = 'homem' | 'mulher' | 'sem-genero' | 'homem-crespo' | 'mulher-crespo-puff';
export type BuddyOutfit = 'fabrica' | 'escritorio';

/**
 * The heads, in the order they are shown. None has a name on the screen: a person picks one by its face (the editor of
 * the avatar shows each as a small picture), and no word says who or how someone is. The ids are only the names of the
 * files and of what is kept on the account.
 */
export const bodies: { id: BuddyBody }[] = [
  { id: 'homem' },
  { id: 'mulher' },
  { id: 'sem-genero' },
  // made after the library, each a head alone (scripts/buddy-blender)
  { id: 'homem-crespo' },
  { id: 'mulher-crespo-puff' },
];
export const outfits: { id: BuddyOutfit; label: string }[] = [
  { id: 'fabrica', label: 'Fábrica' },
  { id: 'escritorio', label: 'Escritório' },
];
// a tone is chosen by its colour: on the screen it has a number, never a name for a person's skin
export const tones = [
  { id: '01-claro', label: 'Tom 1', color: skinColors['01-claro'] },
  { id: '02-claro-moreno', label: 'Tom 2', color: skinColors['02-claro-moreno'] },
  { id: '03-moreno', label: 'Tom 3', color: skinColors['03-moreno'] },
  { id: '04-escuro', label: 'Tom 4', color: skinColors['04-escuro'] },
  { id: '05-retinto', label: 'Tom 5', color: skinColors['05-retinto'] },
] as const;
export type BuddyTone = (typeof tones)[number]['id'];
/**
 * The colours of hair, and of the eyebrows that go with it: the five the library was drawn with, one for each tone
 * (`of`). Any head wears any of them over any skin: the colour comes from the palette of that tone (see partsOf).
 */
export const hairs = [
  { id: 'loiro', label: 'Loiro', color: hairColors.loiro, of: '01-claro' },
  { id: 'castanho-claro', label: 'Castanho claro', color: hairColors['castanho-claro'], of: '02-claro-moreno' },
  { id: 'castanho', label: 'Castanho', color: hairColors.castanho, of: '03-moreno' },
  { id: 'castanho-escuro', label: 'Castanho escuro', color: hairColors['castanho-escuro'], of: '04-escuro' },
  { id: 'preto', label: 'Preto', color: hairColors.preto, of: '05-retinto' },
] as const satisfies readonly { id: string; label: string; color: string; of: BuddyTone }[];
export type BuddyHair = (typeof hairs)[number]['id'];
/** the hair a tone was drawn with: the one of who chose none */
const ownHair = (tone: BuddyTone): BuddyHair => hairs.find(hair => hair.of === tone)!.id;

export interface BuddyLook {
  slug: string;
  body: BuddyBody;
  outfit: BuddyOutfit;
  tone: BuddyTone;
  hair: BuddyHair;
}

/**
 * Every look, by character, then uniform, then from the lightest skin to the darkest. Each with
 * the hair of its tone: the same looks with another hair are not in the list, they are made from these (lookOf).
 */
export const looks: BuddyLook[] = bodies.flatMap(body => outfits.flatMap(outfit => tones.map(tone => ({
  slug: `${body.id}-${outfit.id}-${tone.id}`, body: body.id, outfit: outfit.id, tone: tone.id, hair: ownHair(tone.id),
}))));

export const defaultLook = 'mulher-fabrica-03-moreno';

/** One of the looks of the list with another hair. Its name says the hair only when it is not the one of its tone. */
const withHair = (look: BuddyLook, hair: BuddyHair): BuddyLook => {
  const name = `${look.body}-${look.outfit}-${look.tone}`;
  return { ...look, hair, slug: hair === ownHair(look.tone) ? name : `${name}-cabelo-${hair}` };
};
const marker = '-cabelo-';

/** The look of a name; null for a name that is not one. */
export function lookOf(slug: string | null | undefined): BuddyLook | null {
  if (!slug) return null;
  const listed = looks.find(look => look.slug === slug);
  if (listed) return listed;
  const at = slug.lastIndexOf(marker);
  const base = at > 0 ? looks.find(look => look.slug === slug.slice(0, at)) : undefined;
  const hair = hairs.find(item => item.id === slug.slice(at + marker.length));
  return base && hair ? withHair(base, hair.id) : null;
}

export const findLook = (slug: string | null | undefined): BuddyLook => lookOf(slug) ?? looks.find(look => look.slug === defaultLook)!;

const listedAs = (look: Pick<BuddyLook, 'body' | 'outfit' | 'tone'>) =>
  looks.find(item => item.body === look.body && item.outfit === look.outfit && item.tone === look.tone);
/** a hair the person chose stays through the other choices; the hair of the tone goes with the tone */
const hairAfter = (current: BuddyLook, next: BuddyLook) => (current.hair === ownHair(current.tone) ? next.hair : current.hair);

/** The look with the same choices as this one, but with one of them changed. */
export const changeLook = (current: BuddyLook, change: Partial<Pick<BuddyLook, 'body' | 'outfit' | 'tone' | 'hair'>>): BuddyLook => {
  const next = listedAs({ ...current, ...change });
  return next ? withHair(next, change.hair ?? hairAfter(current, next)) : current;
};

/**
 * The same look on the character `by` places away, going around the ends: the arrows never stop, and they only go
 * through the characters. The uniform, the skin and the hair stay as chosen.
 */
export const stepBody = (current: BuddyLook, by: number): BuddyLook => {
  const at = bodies.findIndex(body => body.id === current.body);
  return changeLook(current, { body: bodies[(at + by + bodies.length) % bodies.length].id });
};

/**
 * A character is not one file: it is put together from parts, each fetched once and shared by every character that
 * takes it (scripts/build-buddy-library.mjs writes them from the whole files of Blender). The skeleton and the
 * animations are the same for everyone; the body is the uniform's; the head is the kind's; the hard hat, fitted to that
 * head, goes with the factory uniform; and the colours are a small palette for each uniform and tone. Going from one
 * look to another only fetches what the two do not share: another tone is another palette, a few kilobytes.
 */
export interface BuddyParts {
  /** the skeleton and the animations */
  moves: string;
  /** the meshes, the body first: its skeleton is the one the others are hung on */
  meshes: string[];
  /** the colours each face of the meshes takes its own from */
  palette: string;
  /** the palette the hair is taken from, for who chose a hair that is not the one of the tone */
  hair?: string;
  /** what of the palette is painted when the character is shown */
  paint: BuddyPaint;
}

/**
 * The cells of the palette (column and row, of its eight by four) that are painted when a character is shown (see
 * brand.ts): the ones that take the company's colours, the first on the uniform and the second on what stands out
 * against it, and the ones of the hair, which the person chooses apart from the tone. Everything else is as the file
 * of the tone has it: the skin, the eyes, the boots.
 */
export interface BuddyPaint { primary: [number, number][]; accent: [number, number][]; hair: [number, number][] }
// the hair and the eyebrows
const hairCells: [number, number][] = [[1, 0]];
const paintOf: Record<BuddyOutfit, BuddyPaint> = {
  // the overalls
  fabrica: { primary: [[0, 1]], accent: [], hair: hairCells },
  // the vest and the top of the badge; and the tie
  escritorio: { primary: [[0, 1], [1, 3]], accent: [[2, 3]], hair: hairCells },
};

// only the addresses are bundled: a part is fetched when a character that takes it is shown. A palette is small enough
// for the build to write it into the script itself, where everyone would carry all of them: it is told not to.
const partFiles = import.meta.glob('./library/*.glb', { eager: true, query: '?url', import: 'default' }) as Record<string, string>;
const paletteFiles = import.meta.glob('./library/paleta-*.png', { eager: true, query: '?no-inline', import: 'default' }) as Record<string, string>;

/** The parts of a character of the library; null for a name that is not one. */
export function partsOf(slug: string | null | undefined): BuddyParts | null {
  const look = lookOf(slug);
  if (!look) return null;
  const part = (name: string) => partFiles[`./library/${name}.glb`];
  const hatted = look.outfit === 'fabrica';
  // under the hard hat a head can be another mesh: hair with volume lies flat above the rim
  const head = (hatted && part(`cabeca-${look.body}-capacete`)) || part(`cabeca-${look.body}`);
  const meshes = [part(`roupa-${look.outfit}`), head, ...(hatted ? [part(`capacete-${look.body}`)] : [])];
  const moves = part('movimentos');
  const paletteOf = (tone: BuddyTone) => paletteFiles[`./library/paleta-${look.outfit}-${tone}.png`];
  const palette = paletteOf(look.tone);
  // another hair is the hair of another tone: it comes from that tone's palette, a few kilobytes
  const worn = hairs.find(item => item.id === look.hair)!.of;
  const hair = worn === look.tone ? undefined : paletteOf(worn);
  return moves && palette && meshes.every(Boolean) && (worn === look.tone || hair) ? { moves, meshes, palette, hair, paint: paintOf[look.outfit] } : null;
}

/**
 * A character for who chose none, where one has to stand (the podium): always one of the neutral ones, picked by the
 * name so that the same person is always the same.
 */
export function standIn(name: string): string {
  const neutral = looks.filter(look => look.body === 'sem-genero');
  let hash = 0;
  for (const letter of name) hash = (hash * 31 + letter.charCodeAt(0)) >>> 0;
  return neutral[hash % neutral.length].slug;
}

/**
 * The pictures of the characters, taken from their 3D by the studio (studio.ts): the whole body standing (`corpo`), for
 * the podium and for where the 3D comes alive over it. A picture is not of a look but of a shape, a head in a uniform:
 * the tone, the hair, the company's colours and its logo are painted on it when it is shown (picture.ts), so a look is
 * never shown from these files as they are. Only the addresses are bundled.
 */
export type BuddyShot = 'corpo';
export const shots: Record<BuddyShot, { wide: number; tall: number }> = { corpo: { wide: 480, tall: 640 } };
/**
 * What of the stage the standing picture is (see aimCamera in character.ts): of the height of the stage's box, it
 * starts `top` down and is `tall` high, in the middle. Who puts the picture where the 3D will come (BuddyFigure) puts
 * it there.
 */
export const figureFrame = { top: 0.12, tall: 0.7 };

/** What a picture is kept of: a head in a uniform. */
export const shapeOf = (look: Pick<BuddyLook, 'body' | 'outfit'>) => `${look.body}-${look.outfit}`;

const pictureFiles = import.meta.glob('./portraits/*.png', { eager: true, query: '?url', import: 'default' }) as Record<string, string>;

/** The files the picture of a look is painted from; null for a name that is not a look, or a shape with no picture yet. */
export function pictureOf(slug: string | null | undefined, shot: BuddyShot): { shape: string; base: string; light: string } | null {
  const look = lookOf(slug);
  if (!look) return null;
  const shape = shapeOf(look);
  const base = pictureFiles[`./portraits/${shape}-${shot}.png`], light = pictureFiles[`./portraits/${shape}-${shot}-luz.png`];
  return base && light ? { shape, base, light } : null;
}
