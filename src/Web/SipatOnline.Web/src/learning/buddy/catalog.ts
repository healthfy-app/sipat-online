/**
 * The characters of the library, all made in Blender on one rig and with the same ten animations: three kinds of
 * character, five skin tones and two uniforms. A look is named `<kind>-<uniform>-<tone>`, and its character is put
 * together from the parts in ./library (see partsOf).
 */
export type BuddyBody = 'homem' | 'mulher' | 'sem-genero';
export type BuddyOutfit = 'fabrica' | 'escritorio';

export const bodies: { id: BuddyBody; label: string }[] = [
  { id: 'homem', label: 'Homem' },
  { id: 'mulher', label: 'Mulher' },
  { id: 'sem-genero', label: 'Neutro' },
];
export const outfits: { id: BuddyOutfit; label: string }[] = [
  { id: 'fabrica', label: 'Fábrica' },
  { id: 'escritorio', label: 'Escritório' },
];
export const tones = [
  { id: '01-claro', label: 'Claro', color: '#F6D2B4' },
  { id: '02-claro-moreno', label: 'Claro moreno', color: '#E6AC82' },
  { id: '03-moreno', label: 'Moreno', color: '#C58A5E' },
  { id: '04-escuro', label: 'Escuro', color: '#8F5A3C' },
  { id: '05-retinto', label: 'Retinto', color: '#5E382A' },
] as const;
export type BuddyTone = (typeof tones)[number]['id'];

export interface BuddyLook {
  slug: string;
  body: BuddyBody;
  outfit: BuddyOutfit;
  tone: BuddyTone;
}

/** In the order the arrows go through them: by kind, then uniform, then from the lightest skin to the darkest. */
export const looks: BuddyLook[] = bodies.flatMap(body => outfits.flatMap(outfit => tones.map(tone => ({
  slug: `${body.id}-${outfit.id}-${tone.id}`, body: body.id, outfit: outfit.id, tone: tone.id,
}))));

export const defaultLook = 'mulher-fabrica-03-moreno';

export const labelOf = (look: BuddyLook) => {
  const tone = tones.find(item => item.id === look.tone)?.label ?? '';
  const outfit = outfits.find(item => item.id === look.outfit)?.label ?? '';
  return { tone, outfit, body: bodies.find(item => item.id === look.body)?.label ?? '' };
};

export const findLook = (slug: string | null | undefined): BuddyLook =>
  looks.find(look => look.slug === slug) ?? looks.find(look => look.slug === defaultLook)!;

/** The look `by` places away, going around the ends: the arrows never stop. */
export const stepLook = (slug: string, by: number): BuddyLook => {
  const at = looks.findIndex(look => look.slug === slug);
  return looks[(Math.max(at, 0) + by + looks.length) % looks.length];
};

/** The look with the same choices as this one, but with one of them changed. */
export const changeLook = (current: BuddyLook, change: Partial<Pick<BuddyLook, 'body' | 'outfit' | 'tone'>>): BuddyLook => {
  const next = { ...current, ...change };
  return looks.find(look => look.body === next.body && look.outfit === next.outfit && look.tone === next.tone) ?? current;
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
  /** what of the palette is the company's to paint */
  paint: BuddyPaint;
}

/**
 * The cells of the palette (column and row, of its eight by four) that take the company's colours (see brand.ts): the
 * first colour on the uniform, the second on what stands out against it. Everything else is the character's own: the
 * skin, the hair, the boots.
 */
export interface BuddyPaint { primary: [number, number][]; accent: [number, number][] }
const paintOf: Record<BuddyOutfit, BuddyPaint> = {
  // the overalls
  fabrica: { primary: [[0, 1]], accent: [] },
  // the vest and the top of the badge; and the tie
  escritorio: { primary: [[0, 1], [1, 3]], accent: [[2, 3]] },
};

// only the addresses are bundled: a part is fetched when a character that takes it is shown. A palette is small enough
// for the build to write it into the script itself, where everyone would carry all of them: it is told not to.
const partFiles = import.meta.glob('./library/*.glb', { eager: true, query: '?url', import: 'default' }) as Record<string, string>;
const paletteFiles = import.meta.glob('./library/paleta-*.png', { eager: true, query: '?no-inline', import: 'default' }) as Record<string, string>;

/** The parts of a character of the library; null for a name that is not one. */
export function partsOf(slug: string | null | undefined): BuddyParts | null {
  const look = looks.find(item => item.slug === slug);
  if (!look) return null;
  const part = (name: string) => partFiles[`./library/${name}.glb`];
  const hatted = look.outfit === 'fabrica';
  // under the hard hat a head can be another mesh: hair with volume lies flat above the rim
  const head = (hatted && part(`cabeca-${look.body}-capacete`)) || part(`cabeca-${look.body}`);
  const meshes = [part(`roupa-${look.outfit}`), head, ...(hatted ? [part(`capacete-${look.body}`)] : [])];
  const moves = part('movimentos');
  const palette = paletteFiles[`./library/paleta-${look.outfit}-${look.tone}.png`];
  return moves && palette && meshes.every(Boolean) ? { moves, meshes, palette, paint: paintOf[look.outfit] } : null;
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
 * the tone, the company's colours and its logo are painted on it when it is shown (picture.ts), so a look is never
 * shown from these files as they are. Only the addresses are bundled.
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
  const look = looks.find(item => item.slug === slug);
  if (!look) return null;
  const shape = shapeOf(look);
  const base = pictureFiles[`./portraits/${shape}-${shot}.png`], light = pictureFiles[`./portraits/${shape}-${shot}-luz.png`];
  return base && light ? { shape, base, light } : null;
}
