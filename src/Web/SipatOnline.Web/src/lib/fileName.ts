/** A title as a piece of a file's name: no accents, small letters, and a hyphen for everything else. */
export const slug = (text: string): string => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()
  .replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
