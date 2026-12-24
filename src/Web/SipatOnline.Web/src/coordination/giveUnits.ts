import { delegateCoordination, setCoordination, type CompanyTeam } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { afterwards, inWords, type DelegatePerson } from './delegation';

/** What is told about a delegation, and who was left out of it. */
export interface Delegated { message: string; kept: { id: string; name: string; reason: string }[] }

/** The one person it is about (if only one), what they coordinate now, and the units that can be marked. */
export function unitsAtStake(team: CompanyTeam, people: DelegatePerson[]) {
  const single = people.length === 1 ? people[0] : null;
  const had = single ? team.units.filter(unit => unit.coordinators.some(person => person.id === single.id)).map(unit => unit.id) : [];
  const units = team.units.filter(unit => unit.isActive || had.includes(unit.id));
  const nameOf = (id: string | null | undefined) => team.units.find(unit => unit.id === id)?.name ?? null;
  const isOffered = (id: string | null) => id !== null && units.some(unit => unit.id === id && unit.isActive);
  return { single, had, units, nameOf, isOffered };
}

/** One person coordinates exactly what was marked; many are given their own units, or all the marked ones. */
export async function giveUnits({ single, people, own, chosen, nameOf }: {
  single: DelegatePerson | null; people: DelegatePerson[]; own: boolean; chosen: string[]; nameOf: (id: string) => string | null;
}): Promise<Delegated> {
  if (single) {
    const result = await setCoordination(single.id, chosen);
    return { kept: [], message: result.units.length === 0 ? `${single.name} não coordena mais nenhuma unidade.`
      : `${single.name} agora coordena ${inWords(result.units.map(unit => unit.name))}. ${afterwards}` };
  }
  const result = await delegateCoordination(own ? { userIds: people.map(person => person.id), own: true } : { userIds: people.map(person => person.id), unitIds: chosen });
  const message = result.delegated === 0 ? '' : `${pluralize(result.delegated, 'pessoa agora coordena', 'pessoas agora coordenam')} ${own ? 'a própria unidade' : inWords(chosen.map(id => nameOf(id) ?? ''))}. Quem já estiver com a plataforma aberta vê a gestão ao atualizar a página ou em até 5 minutos.`;
  return { kept: result.kept, message };
}

/** Who stops being of the person, and whether there is anything to save. */
export function changeOfUnits({ single, had, chosen, own, people, isOffered }: {
  single: DelegatePerson | null; had: string[]; chosen: ReadonlySet<string>; own: boolean; people: DelegatePerson[]; isOffered: (id: string | null) => boolean;
}) {
  const left = had.filter(id => !chosen.has(id));
  const changed = single ? left.length > 0 || [...chosen].some(id => !had.includes(id)) : own ? people.some(person => isOffered(person.unitId)) : chosen.size > 0;
  return { left, changed, removing: single !== null && had.length > 0 && chosen.size === 0 };
}
