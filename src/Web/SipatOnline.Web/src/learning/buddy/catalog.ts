/**
 * The characters of the library, all made in Blender on one rig and with the same ten animations: three kinds of
 * character, five skin tones and two uniforms. The file of each is named `<kind>-<uniform>-<tone>.glb` in ./library.
 */
export type BuddyBody = 'homem' | 'mulher' | 'sem-genero';
export type BuddyOutfit = 'fabrica' | 'escritorio';

export const bodies: { id: BuddyBody; label: string }[] = [
  { id: 'homem', label: 'Homem' },
  { id: 'mulher', label: 'Mulher' },
  { id: 'sem-genero', label: 'Sem gênero' },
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

// each file is fetched only when its character is shown
export const buddyFiles = import.meta.glob('./library/*.glb', { query: '?url', import: 'default' }) as Record<string, () => Promise<string>>;

export const modelUrl = async (slug: string): Promise<string | null> => {
  const load = buddyFiles[`./library/${slug}.glb`];
  return load ? load() : null;
};

const choiceKey = (who: string) => `sipat:buddy-look:${who}`;
export function readLook(who: string): BuddyLook {
  try { return findLook(localStorage.getItem(choiceKey(who))); } catch { return findLook(null); }
}
export function writeLook(who: string, look: BuddyLook) {
  try { localStorage.setItem(choiceKey(who), look.slug); } catch { /* private mode: it is asked again next time */ }
}
