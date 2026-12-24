import { plural } from '../lib/format';

export const pluralize = plural;
export const percentOf = (part: number, whole: number) => (whole > 0 ? Math.round((part / whole) * 100) : 0);
