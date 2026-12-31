import { useMemo } from 'react';
import { PersonName } from '@/collaborators/person/PersonName';
import { formatShortDate, statusShortLabels, type ParticipantRow } from '@/dashboard/companyDashboardData';
import { participantProgressStatuses } from '@/dashboard/participantProgress';
import { statusColors } from '@/dashboard/statusColors';
import { RecordList } from '@/drill/RecordList';
import type { RecordColumn } from '@/drill/RecordTable';
import type { PeopleGroup } from './peopleGroups';

type Column = 'name' | 'told' | 'unit' | 'status' | 'progress' | 'access';
const words = (row: ParticipantRow) => [row.displayName, row.loginIdentifier];

/** The people a number of the overview counts, whoever is furthest first. `unitOf`: where each one is, when there is more than one place. */
export default function PeopleRecords({ group, rows, unitOf, onOpen }: {
  group: PeopleGroup; rows: readonly ParticipantRow[]; unitOf?: (id: string) => string | undefined; onOpen: (personId: string) => void;
}) {
  const people = useMemo(() => rows.filter(row => group.people.has(row.id)), [group, rows]);
  const columns = useMemo(() => {
    const told = group.told?.read();
    // who receives nothing has no situation to tell
    const receiving = people.some(row => row.assignedTrackCount > 0);
    const all: (RecordColumn<ParticipantRow, Column> | false | undefined)[] = [
      { key: 'name', label: 'Colaborador', by: row => row.displayName, show: row => <PersonName login={row.loginIdentifier} name={row.displayName} /> },
      group.told && { key: 'told', label: group.told.label, by: row => told?.get(row.id)?.by, show: row => told?.get(row.id)?.text, first: 'descending', className: 'tabular-nums' },
      unitOf && !group.inOneUnit && { key: 'unit', label: 'Unidade', by: row => unitOf(row.id), show: row => <span data-no-translate>{unitOf(row.id)}</span>, className: 'max-sm:hidden' },
      receiving && {
        key: 'status', label: 'Situação', by: row => -participantProgressStatuses.indexOf(row.status), first: 'descending', className: 'max-sm:hidden',
        show: row => <span className="inline-flex items-center gap-2 whitespace-nowrap">
          <span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors[row.status] }} />{statusShortLabels[row.status]}
        </span>,
      },
      receiving && { key: 'progress', label: 'Progresso', by: row => row.progressPercentage, show: row => `${row.progressPercentage}%`, first: 'descending', className: 'text-right tabular-nums' },
      receiving && {
        key: 'access', label: 'Último acesso', by: row => (row.lastAccessedAt ? Date.parse(row.lastAccessedAt) : null), show: row => formatShortDate(row.lastAccessedAt),
        first: 'descending', className: 'text-right tabular-nums',
      },
    ];
    return all.filter(column => !!column);
  }, [group, people, unitOf]);
  const start = group.told ? 'told' : columns.some(column => column.key === 'progress') ? 'progress' : 'name';
  return <RecordList columns={columns} empty="Ninguém está aqui agora." find="Buscar por nome ou login" label={group.title} onOpen={row => onOpen(row.id)} rows={people} start={start} words={words} />;
}
