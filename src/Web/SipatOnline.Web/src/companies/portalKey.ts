import { limits } from '@/lib/limits';

/** The beginning of a portal's address taken from a name: no accents, small letters, and a hyphen for everything else. */
export const portalKey = (name: string) => name.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase()
  .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, limits.companyKey);
