import { useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { listTrainingsWithVideo, type CompanyVideoTraining, type PartAsked, type TrainingWithVideo } from '@/api';
import { RecordList } from '@/drill/RecordList';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import { trainingBoard } from '@/trainings/trainingBoard';
import { periodLabel } from '@/trainings/trainingFormat';

interface Dated { title: string; startsAt: string | null; endsAt: string | null }

const titleColumn: RecordColumn<Dated, 'title'> = {
  key: 'title', label: 'Treinamento', by: row => row.title, show: row => <strong className="font-medium wrap-anywhere" data-no-translate>{row.title}</strong>,
};
const periodColumn: RecordColumn<Dated, 'startsAt'> = {
  key: 'startsAt', label: 'Período', by: row => (row.startsAt ? Date.parse(row.startsAt) : null), first: 'descending', className: 'whitespace-nowrap tabular-nums',
  show: row => row.startsAt && row.endsAt && periodLabel(row.startsAt, row.endsAt),
};
const ownColumns: readonly RecordColumn<CompanyVideoTraining, 'title' | 'startsAt'>[] = [titleColumn, periodColumn];
const everyColumn: readonly RecordColumn<TrainingWithVideo, 'title' | 'company' | 'startsAt'>[] = [
  titleColumn,
  { key: 'company', label: 'Empresa', by: row => row.company, show: row => <span data-no-translate>{row.company}</span>, missing: 'Modelo da operação' },
  periodColumn,
];

const list = { label: 'Treinamentos com o vídeo', empty: 'Nenhum treinamento tem este vídeo.' };
const wordsOf = (row: Dated) => [row.title];

/** The trainings of the company that have a video it sent; each one opens on its days. */
export function OwnTrainings({ trainings }: { trainings: readonly CompanyVideoTraining[] }) {
  const navigate = useNavigate();
  return <RecordList {...list} columns={ownColumns} find="Buscar treinamento" onOpen={row => void navigate(`/admin/treinamentos/${row.id}`)} rows={trainings} start="startsAt" words={wordsOf} />;
}

/** The trainings that have a video of the library, of every company and the models. */
export function EveryTraining({ videoId }: { videoId: string }) {
  const navigate = useNavigate();
  const read = useCallback((part: PartAsked) => listTrainingsWithVideo(videoId, part), [videoId]);
  return <ServerRecordList {...list} columns={everyColumn} find="Buscar treinamento ou empresa" onOpen={row => void navigate(trainingBoard({ ...row, courseId: row.id }))} read={read} start="startsAt" />;
}
