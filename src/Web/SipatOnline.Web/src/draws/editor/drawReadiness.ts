import type { DrawMode, DrawPreview } from '@/api';
import { unitKey, type Prize } from './drawForm';
import { brasiliaInstant } from '@/draws/drawWords';
import type { When } from './DrawWhen';

/** What the filled-in draw comes to, what is missing in it, and which of the three steps can be left behind. */
export function drawReadiness({ name, list, mode, when }: { name: string; list: Prize[]; mode: DrawMode; when: When },
  preview: DrawPreview | null, marked: Set<string> | null) {
  const units = (preview?.units ?? []).filter(unit => mode === 'Company' || unit.unitId !== null);
  const chosen = units.filter(unit => marked?.has(unitKey(unit.unitId)));
  const eligible = chosen.reduce((sum, unit) => sum + unit.eligible, 0);
  // by hand, an urn with nobody is not drawn; set ahead, each marked unit may have people by then
  const urns = when.now ? chosen.filter(unit => unit.eligible > 0).length : chosen.length;
  const day = preview?.days.find(item => item.id === when.dayId) ?? null;
  const past = !when.now && !!day?.date && /^\d{2}:\d{2}$/.test(when.time) && brasiliaInstant(day.date, when.time) <= Date.now();
  const missing = {
    name: name.trim().length === 0,
    prizes: list.some(prize => prize.name.trim().length === 0),
    units: preview !== null && chosen.length === 0 && (mode === 'Unit' || units.length > 0),
    time: !when.now && !/^\d{2}:\d{2}$/.test(when.time),
    nobody: when.now && eligible === 0,
  };
  const ready = [!missing.name && !missing.prizes, preview !== null && !missing.units, preview !== null && !missing.time && !past && !missing.nobody];
  return { eligible, urns, past, missing, ready };
}
