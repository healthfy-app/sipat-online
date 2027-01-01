import { useNavigate } from 'react-router-dom';
import type { Part, PartAsked, UsingTraining } from '@/api';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import { trainingBoard } from './trainingBoard';
import { trainingPeriodColumn, trainingTitleColumn } from './trainingColumns';

const columns: readonly RecordColumn<UsingTraining, 'title' | 'company' | 'startsAt'>[] = [
  trainingTitleColumn,
  { key: 'company', label: 'Empresa', by: row => row.company, show: row => <span data-no-translate>{row.company}</span>, missing: 'Modelo da operação' },
  trainingPeriodColumn,
];

/** The trainings that use something of the library, of every company and the models. `read` is the same from one render to the next. */
export function UsingTrainings({ read, label, empty }: { read: (part: PartAsked) => Promise<Part<UsingTraining>>; label: string; empty: string }) {
  const navigate = useNavigate();
  return <ServerRecordList columns={columns} empty={empty} find="Buscar treinamento ou empresa" label={label} onOpen={row => void navigate(trainingBoard({ ...row, courseId: row.id }))} read={read} start="startsAt" />;
}
