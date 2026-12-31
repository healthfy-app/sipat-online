import type { DrawMode, DrawPreview, DrawPreviewUnit } from '@/api';

const NONE = 'none';
/** What a unit is marked by; who has no unit has a mark of their own. */
export const unitKey = (unitId: string | null) => unitId ?? NONE;

/** The units there are to mark: by unit, who has none is in no urn. */
export const unitsToMark = (preview: DrawPreview, mode: DrawMode): DrawPreviewUnit[] =>
  preview.units.filter(unit => mode === 'Company' || unit.unitId !== null);

/** Whether every unit is marked. Only then who has no unit goes in too: a draw is of some units, or of the whole company. */
export const everyUnitMarked = (preview: DrawPreview, marked: ReadonlySet<string> | null) =>
  preview.units.every(unit => unit.unitId === null || (marked?.has(unit.unitId) ?? false));

/** The ones that go in, of the marked ones. */
export function goingIn(preview: DrawPreview, mode: DrawMode, marked: ReadonlySet<string> | null): DrawPreviewUnit[] {
  const chosen = unitsToMark(preview, mode).filter(unit => marked?.has(unitKey(unit.unitId)));
  return everyUnitMarked(preview, marked) ? chosen : chosen.filter(unit => unit.unitId !== null);
}

/** The same, as the server takes them: none is the whole company, when everything (with who has no unit) is marked. */
export function chosenUnitIds(preview: DrawPreview, mode: DrawMode, marked: ReadonlySet<string> | null): string[] {
  const every = mode === 'Company' && preview.wholeCompany && preview.units.every(unit => marked?.has(unitKey(unit.unitId)));
  return every ? [] : goingIn(preview, mode, marked).flatMap(unit => (unit.unitId ? [unit.unitId] : []));
}
