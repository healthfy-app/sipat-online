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
  const meshes = [part(`roupa-${look.outfit}`), part(`cabeca-${look.body}`), ...(look.outfit === 'fabrica' ? [part(`capacete-${look.body}`)] : [])];
  const moves = part('movimentos');
  const palette = paletteFiles[`./library/paleta-${look.outfit}-${look.tone}.png`];
  return moves && palette && meshes.every(Boolean) ? { moves, meshes, palette, paint: paintOf[look.outfit] } : null;
}

/**
 * A picture of each character, drawn from its model in Blender (scripts/render-buddy-portraits.py): the face, for a
 * line of a list, and the whole body standing, for the podium. Only the addresses are bundled; a picture is fetched
 * when it is shown, and it weighs far less than the model.
 */
const faces = import.meta.glob('./portraits/*-rosto.png', { eager: true, query: '?url', import: 'default' }) as Record<string, string>;
const figures = import.meta.glob('./portraits/*-corpo.png', { eager: true, query: '?url', import: 'default' }) as Record<string, string>;

/** The face of a character of the library; null for a name that is not one. */
export const faceOf = (slug: string | null | undefined): string | null => (slug && faces[`./portraits/${slug}-rosto.png`]) || null;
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

/** The whole body of a character of the library, standing; null for a name that is not one. */
export const figureOf = (slug: string | null | undefined): string | null => (slug && figures[`./portraits/${slug}-corpo.png`]) || null;
