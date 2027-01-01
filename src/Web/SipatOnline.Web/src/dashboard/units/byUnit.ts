/** How a person is in what is on screen: with nothing left to do, with something to finish, or not started. */
export type UnitGroup = 'ok' | 'behind' | 'not-started';

export interface UnitRow {
  /** null: the people with no unit. */
  unitId: string | null;
  name: string;
  people: ReadonlySet<string>;
  /** Who of them is in each group; the three add up to everyone. */
  groups: Record<UnitGroup, ReadonlySet<string>>;
  okPercent: number;
}
interface UnitLine extends UnitRow { people: Set<string>; groups: Record<UnitGroup, Set<string>> }

const byName = new Intl.Collator('pt-BR');

/**
 * How each unit is doing in the training on screen: who of it receives it, by how they are in it (`groupOf` says it). The
 * unit that needs the most attention comes first (the smallest share with nothing left to do), the people with no unit
 * last; a unit nobody of which receives it is left out.
 */
export function byUnit<Row extends { id: string; isActive: boolean }>(
  rows: readonly Row[],
  profiles: ReadonlyMap<string, { unitId: string | null }>,
  units: readonly { id: string; name: string }[],
  groupOf: (row: Row) => UnitGroup,
): UnitRow[] {
  const lines = new Map<string | null, UnitLine>();
  const names = new Map(units.map(unit => [unit.id, unit.name]));
  for (const row of rows) {
    if (!row.isActive) continue;
    const id = profiles.get(row.id)?.unitId ?? null;
    // someone whose unit is not in the list counts with the people of no unit
    const unitId = id !== null && names.has(id) ? id : null;
    let line = lines.get(unitId);
    if (!line) {
      line = { unitId, name: unitId === null ? 'Sem unidade' : names.get(unitId)!, people: new Set(), groups: { ok: new Set(), behind: new Set(), 'not-started': new Set() }, okPercent: 0 };
      lines.set(unitId, line);
    }
    line.people.add(row.id);
    line.groups[groupOf(row)].add(row.id);
  }
  for (const line of lines.values()) line.okPercent = Math.round(line.groups.ok.size / line.people.size * 100);
  const none = lines.get(null);
  lines.delete(null);
  return [
    ...[...lines.values()].sort((left, right) => left.okPercent - right.okPercent || byName.compare(left.name, right.name)),
    ...(none ? [none] : []),
  ];
}
