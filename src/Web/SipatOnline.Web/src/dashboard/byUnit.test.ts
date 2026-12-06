import { describe, expect, it } from 'vitest';
import { byUnit, type UnitGroup } from './byUnit';

const row = (id: string, group: UnitGroup, isActive = true) => ({ id, group, isActive });
const groupOf = (item: { group: UnitGroup }) => item.group;
const units = [{ id: 'sp', name: 'São Paulo' }, { id: 'minas', name: 'Minas Gerais' }, { id: 'rio', name: 'Rio de Janeiro' }];
const profiles = new Map([
  ['a', { unitId: 'sp' }], ['b', { unitId: 'sp' }], ['c', { unitId: 'sp' }], ['d', { unitId: 'minas' }], ['e', { unitId: null }], ['f', { unitId: 'sp' }],
  ['g', { unitId: 'fechada' }],
]);

describe('how each unit is doing', () => {
  it('counts the active people of each unit by group, the unit that needs most attention first and those of no unit last', () => {
    const rows = [row('a', 'ok'), row('b', 'ok'), row('c', 'not-started'), row('d', 'behind'), row('e', 'behind'), row('f', 'ok', false), row('g', 'ok')];
    expect(byUnit(rows, profiles, units, groupOf)).toEqual([
      { unitId: 'minas', name: 'Minas Gerais', people: 1, ok: 0, behind: 1, notStarted: 0, okPercent: 0 },
      { unitId: 'sp', name: 'São Paulo', people: 3, ok: 2, behind: 0, notStarted: 1, okPercent: 67 },
      // someone of a unit that is not in the list counts with no unit
      { unitId: null, name: 'Sem unidade', people: 2, ok: 1, behind: 1, notStarted: 0, okPercent: 50 },
    ]);
  });

  it('leaves out a unit with nobody, and the line of no unit when everyone has one', () => {
    expect(byUnit([row('a', 'ok')], profiles, units, groupOf)).toEqual([
      { unitId: 'sp', name: 'São Paulo', people: 1, ok: 1, behind: 0, notStarted: 0, okPercent: 100 },
    ]);
  });

  it('puts units that tie in alphabetical order', () => {
    expect(byUnit([row('a', 'behind'), row('d', 'behind')], profiles, units, groupOf).map(line => line.name)).toEqual(['Minas Gerais', 'São Paulo']);
  });
});
