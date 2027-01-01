import { useCallback } from 'react';
import { listDrawUrn, listUrnAhead, type DrawChosen, type Part, type PartAsked, type UrnPerson } from '@/api';
import { sectorColumn, unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { countColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';

const columns: readonly RecordColumn<UrnPerson, 'name' | 'unit' | 'sector' | 'daysDone' | 'chances'>[] = [
  whoColumn(), unitColumn, sectorColumn, countColumn('daysDone', 'Dias', person => person.daysDone), countColumn('chances', 'Chances', person => person.chances),
];

interface Shown { label: string; onOpen: (personId: string) => void }

function UrnPeople({ label, onOpen, read }: Shown & { read: (part: PartAsked) => Promise<Part<UrnPerson>> }) {
  return <ServerRecordList columns={columns} empty="Ninguém está na urna." find="Buscar por nome" label={label} onOpen={person => onOpen(person.id)}
    opens={person => person.isActive} read={read} start="name" />;
}

/** Who is in the urn of a draw that started, or who is left of it for one of its rounds. */
export function StartedUrn({ drawId, round, ...shown }: Shown & { drawId: string; round: number | null }) {
  const read = useCallback((part: PartAsked) => listDrawUrn(drawId, round, part), [drawId, round]);
  return <UrnPeople read={read} {...shown} />;
}

/** Who would be in the urn of a draw being chosen, if it were now. */
export function UrnAhead({ chosen, ...shown }: Shown & { chosen: DrawChosen }) {
  // the choices are the same until one changes, however often the window is drawn
  const said = JSON.stringify(chosen);
  const read = useCallback((part: PartAsked) => listUrnAhead(JSON.parse(said) as DrawChosen, part), [said]);
  return <UrnPeople read={read} {...shown} />;
}
