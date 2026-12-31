import { useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { listTrainingsWithVideo, type CompanyVideoTraining, type PartAsked } from '@/api';
import { RecordList } from '@/drill/RecordList';
import type { RecordColumn } from '@/drill/RecordTable';
import { trainingPeriodColumn, trainingTitleColumn } from '@/trainings/trainingColumns';
import { UsingTrainings } from '@/trainings/UsingTrainings';

const ownColumns: readonly RecordColumn<CompanyVideoTraining, 'title' | 'startsAt'>[] = [trainingTitleColumn, trainingPeriodColumn];
const list = { label: 'Treinamentos com o vídeo', empty: 'Nenhum treinamento tem este vídeo.' };
const wordsOf = (row: CompanyVideoTraining) => [row.title];

/** The trainings of the company that have a video it sent; each one opens on its days. */
export function OwnTrainings({ trainings }: { trainings: readonly CompanyVideoTraining[] }) {
  const navigate = useNavigate();
  return <RecordList {...list} columns={ownColumns} find="Buscar treinamento" onOpen={row => void navigate(`/admin/treinamentos/${row.id}`)} rows={trainings} start="startsAt" words={wordsOf} />;
}

/** The trainings that have a video of the library, of every company and the models. */
export function EveryTraining({ videoId }: { videoId: string }) {
  return <UsingTrainings {...list} read={useCallback((part: PartAsked) => listTrainingsWithVideo(videoId, part), [videoId])} />;
}
