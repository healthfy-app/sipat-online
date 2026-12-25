import type { CompanyRegistry, ParticipantProfile, PlacementResult, RegistryItem, RegistryKind } from '@/api';
import type { Choice, Mark } from '@/components/ui/choice-list';
import { pluralize } from '@/courseEditor/courseFormat';

export type Tab = 'unit' | 'sector';
/** What "no unit" / "no sector" is in the list. */
export const none = 'none';
/** What was picked in each list (undefined: not touched, so nobody changes). */
export type Picked = { unit?: string; sector?: string };

export const words = {
  unit: { kind: 'units' as RegistryKind, tab: 'Unidades', noun: 'unidade', without: 'Sem unidade', stay: (people: number) => `${pluralize(people, 'pessoa continua', 'pessoas continuam')} nela; ela só deixa de ser oferecida.`, empty: 'Ninguém está nela.', hint: 'A unidade em que as pessoas trabalham. Cada pessoa tem uma.' },
  sector: { kind: 'sectors' as RegistryKind, tab: 'Setores', noun: 'setor', without: 'Sem setor', stay: (people: number) => `${pluralize(people, 'pessoa continua', 'pessoas continuam')} nele; ele só deixa de ser oferecido.`, empty: 'Ninguém está nele.', hint: 'O setor das pessoas dentro da unidade. Cada pessoa tem um.' },
};

/** What the move did, in one sentence: who moved where, the trainings they received, the untouched days that left. */
export function sentence(result: PlacementResult, tab: Tab, name: string | null): string {
  const one = result.changed === 1;
  let text = name === null ? `${pluralize(result.changed, 'colaborador ficou', 'colaboradores ficaram')} ${words[tab].without.toLowerCase()}`
    : `${pluralize(result.changed, 'colaborador passou', 'colaboradores passaram')} para ${name}`;
  if (result.receivedTrainings.length > 0) text += ` e ${one ? 'recebeu' : 'receberam'} ${result.receivedTrainings.join(', ')}`;
  if (result.removed > 0) text += ` · ${pluralize(result.removed, 'dia', 'dias')} de treinamentos não iniciados ${result.removed === 1 ? 'saiu' : 'saíram'}`;
  return `${text}.`;
}

/** What the list of one tab offers to the people chosen, and how each choice is marked. */
export function placementChoices({ registry, profiles, people, picked, tab, mine }: {
  registry: CompanyRegistry; profiles: ReadonlyMap<string, ParticipantProfile>; people: string[]; picked: Picked; tab: Tab; mine: boolean;
}) {
  const text = words[tab];
  // the sectors offered are the ones of the unit: the one just picked in the other tab, else the one the people share
  const units = new Set(people.map(id => profiles.get(id)?.unitId ?? null));
  const sectorUnitId = picked.unit !== undefined ? (picked.unit === none ? null : picked.unit) : units.size === 1 ? [...units][0] : null;
  const sectorUnit = registry.units.find(unit => unit.id === sectorUnitId) ?? null;
  const links = sectorUnit && registry.unitSectors ? registry.unitSectors.filter(link => link.unitId === sectorUnit.id) : null;
  const inUnit = tab === 'sector' && links !== null;
  // a sector some of the people are in, or just picked, stays in view even if the unit does not have it yet
  const held = new Set([...people.map(id => profiles.get(id)?.sectorId ?? none), picked.sector ?? none]);
  const items: RegistryItem[] = (inUnit ? registry.sectors.filter(sector => links.some(link => link.sectorId === sector.id) || held.has(sector.id)) : registry[text.kind])
    .map(item => inUnit ? { ...item, peopleCount: links.find(link => link.sectorId === item.id)?.peopleCount ?? 0 } : item);
  const placeOf = (id: string) => (tab === 'unit' ? profiles.get(id)?.unitId : profiles.get(id)?.sectorId) ?? none;
  const choices: Choice[] = [
    ...(mine && tab === 'unit' ? [] : [{ id: none, title: text.without, ours: true }]),
    ...items.filter(item => item.isActive).map(item => ({ id: item.id, title: item.name, hint: pluralize(item.peopleCount, 'pessoa', 'pessoas') })),
  ];
  const marks = new Map(choices.map(choice => {
    if (picked[tab] !== undefined) return [choice.id, (picked[tab] === choice.id ? 'all' : 'none') as Mark];
    const count = people.filter(id => placeOf(id) === choice.id).length;
    return [choice.id, (count === 0 ? 'none' : count === people.length ? 'all' : 'some') as Mark];
  }));
  return { sectorUnit, inUnit, items, choices, marks };
}
