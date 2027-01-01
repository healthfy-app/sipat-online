import type { RecordColumn } from '@/drill/RecordTable';
import { periodLabel } from './trainingFormat';

interface Dated { title: string; startsAt: string | null; endsAt: string | null }

/** A training on a list of trainings: what it is called and when it is. */
export const trainingTitleColumn: RecordColumn<Dated, 'title'> = {
  key: 'title', label: 'Treinamento', by: row => row.title, show: row => <strong className="font-medium wrap-anywhere" data-no-translate>{row.title}</strong>,
};
export const trainingPeriodColumn: RecordColumn<Dated, 'startsAt'> = {
  key: 'startsAt', label: 'Período', by: row => (row.startsAt ? Date.parse(row.startsAt) : null), first: 'descending', className: 'whitespace-nowrap tabular-nums',
  show: row => row.startsAt && row.endsAt && periodLabel(row.startsAt, row.endsAt),
};
