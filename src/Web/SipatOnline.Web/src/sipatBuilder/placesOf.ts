import type { DaySlots } from './model';

/** Where each item the days hold already is, as "Dia 2"; the first day wins. */
export function placesOf(days: DaySlots[], word: string, pick: (day: DaySlots) => (string | null)[]): Map<string, string> {
  const places = new Map<string, string>();
  days.forEach((day, index) => pick(day).forEach(id => { if (id && !places.has(id)) places.set(id, `${word} ${index + 1}`); }));
  return places;
}
