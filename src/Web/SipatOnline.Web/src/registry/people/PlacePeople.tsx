import { useCallback, useMemo } from 'react';
import { listRegistryPeople, type PartAsked, type PeoplePlace, type RegistryPerson } from '@/api';
import { sectorColumn, unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';

/** Who is in a place of the company, by name. What the place says of all of them is not said again of each one. */
export function PlacePeople({ place: { unitId, sectorId }, label, onOpen }: { place: PeoplePlace; label: string; onOpen: (personId: string) => void }) {
  const read = useCallback((part: PartAsked) => listRegistryPeople({ unitId, sectorId }, part), [unitId, sectorId]);
  const columns = useMemo((): RecordColumn<RegistryPerson, 'name' | 'unit' | 'sector'>[] =>
    [whoColumn(), ...(unitId ? [] : [unitColumn]), ...(sectorId ? [] : [sectorColumn])], [unitId, sectorId]);
  return <ServerRecordList columns={columns} empty="Ninguém está aqui agora." find="Buscar por nome ou login" label={label} onOpen={person => onOpen(person.id)} read={read} start="name" />;
}
