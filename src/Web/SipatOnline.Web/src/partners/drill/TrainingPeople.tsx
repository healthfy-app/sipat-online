import { useCallback } from 'react';
import type { PartAsked } from '@/api';
import { unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { ServerRecordList } from '@/drill/ServerRecordList';
import type { SortDirection } from '@/components/ui/sort';
import type { RecordColumn } from '@/drill/RecordTable';
import { brasiliaShortMoment } from '@/lib/format';
import { listPartnerTrainingPeople } from '../api';

const finishedAt = (first: SortDirection): RecordColumn<{ finishedAt: string | null }, 'finishedAt'> => ({
  key: 'finishedAt', label: 'Concluiu em', by: row => row.finishedAt, show: row => brasiliaShortMoment(row.finishedAt!), missing: 'Ainda não', first, className: 'whitespace-nowrap text-right tabular-nums',
});
const whoFinished = [whoColumn(), unitColumn, finishedAt('descending')];
const whoReceived = [whoColumn(), unitColumn, finishedAt('ascending')];

/** Who finished a training of a partner's company, the last to do it first; or everyone who received it, first who has yet to finish. */
export function TrainingPeople({ trainingId, finished, onOpen }: { trainingId: string; finished: boolean; onOpen: (personId: string) => void }) {
  const read = useCallback((part: PartAsked) => listPartnerTrainingPeople(trainingId, finished, part), [trainingId, finished]);
  return <ServerRecordList columns={finished ? whoFinished : whoReceived} empty={finished ? 'Ninguém concluiu ainda.' : 'Ninguém recebeu ainda.'} find="Buscar por nome ou login"
    label={finished ? 'Quem concluiu' : 'Quem recebeu'} onOpen={row => onOpen(row.id)} opens={row => row.person !== null} read={read} start="finishedAt" />;
}
