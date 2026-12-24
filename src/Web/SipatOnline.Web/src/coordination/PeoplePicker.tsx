import { useMemo, useState } from 'react';
import { listAllParticipants, listParticipantProfiles } from '@/api';
import { Input } from '@/components/ui/input';
import { plain } from '@/lib/search';
import { companyRegistry } from '@/collaborators/companyPeople';

/** Someone who can be chosen, with where they work. */
export interface PickablePerson { id: string; name: string; login: string; unitId: string | null; unitName: string | null }

/** The people of the company with access who are not of its administration: who can be given a level. */
export async function readPickable(): Promise<PickablePerson[]> {
  const [people, profiles, registry] = await Promise.all([listAllParticipants(), listParticipantProfiles(), companyRegistry()]);
  const unitOf = new Map(profiles.map(profile => [profile.id, profile.unitId]));
  const names = new Map(registry.units.map(unit => [unit.id, unit.name]));
  return people.filter(person => person.isActive && person.level !== 'Administrator').map(person => {
    const unitId = unitOf.get(person.id) ?? null;
    return { id: person.id, name: person.displayName, login: person.loginIdentifier, unitId, unitName: unitId ? names.get(unitId) ?? null : null };
  }).sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
}

/** How many show at once: the search finds the others. */
const shownAtOnce = 60;

/** A list of people to choose from, by name or login: the ones given in `first` come before the others. */
export function PeoplePicker({ people, selected, onToggle, first, label, single = false }: {
  people: PickablePerson[];
  selected: ReadonlySet<string>;
  onToggle: (id: string) => void;
  first?: (person: PickablePerson) => boolean;
  label: string;
  single?: boolean;
}) {
  const [query, setQuery] = useState('');
  const found = useMemo(() => {
    const term = plain(query.trim());
    const matching = term ? people.filter(person => plain(`${person.name} ${person.login}`).includes(term)) : people;
    return first ? [...matching.filter(first), ...matching.filter(person => !first(person))] : matching;
  }, [people, query, first]);
  // who is chosen never leaves the screen for being beyond the first ones
  const shown = found.filter((person, index) => index < shownAtOnce || selected.has(person.id));
  return <div className="grid gap-2">
    <Input aria-label="Buscar por nome ou login" data-autofocus onChange={event => setQuery(event.target.value)} placeholder="Buscar por nome ou login" type="search" value={query} />
    <ul aria-label={label} className="m-0 grid max-h-[min(22rem,45vh)] list-none content-start overflow-y-auto rounded-md border border-border p-1">
      {shown.length === 0 && <li className="p-3 text-sm text-muted-foreground">Ninguém com esse nome ou login.</li>}
      {shown.map(person => <li key={person.id}>
        <label className="m-0 flex min-h-11 cursor-pointer items-center gap-2.5 rounded-md px-2 py-1.5 text-sm leading-snug hover:bg-muted">
          <input checked={selected.has(person.id)} className="size-4 shrink-0 accent-primary" name={single ? 'person' : undefined} onChange={() => onToggle(person.id)} type={single ? 'radio' : 'checkbox'} />
          <span className="grid min-w-0 flex-1">
            <strong className="truncate font-semibold" data-no-translate>{person.name}</strong>
            <span className="truncate text-xs text-muted-foreground">{person.login}</span>
          </span>
          <span className="max-w-[40%] shrink-0 truncate text-right text-xs text-muted-foreground">{person.unitName ? <span data-no-translate>{person.unitName}</span> : 'Sem unidade'}</span>
        </label>
      </li>)}
      {found.length > shown.length && <li className="p-2 text-xs text-muted-foreground">{`mais ${(found.length - shown.length).toLocaleString('pt-BR')}: escreva o nome para encontrar.`}</li>}
    </ul>
  </div>;
}
