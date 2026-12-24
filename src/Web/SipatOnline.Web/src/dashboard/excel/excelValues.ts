// Dates, columns and days as the tabs of the Excel report write them.
import type { CompanyLearningOverview } from '@/dashboard/participantProgress';

export const MS_PER_DAY = 86_400_000;

type Track = CompanyLearningOverview['trackProgress'][number];

// by id too, so trainings of the same name stay apart
export const byTrainingAndDay = (a: Track, b: Track) => (a.trainingTitle ?? '').localeCompare(b.trainingTitle ?? '', 'pt-BR')
  || (a.trainingId ?? '').localeCompare(b.trainingId ?? '')
  || (a.dayPosition ?? 1e6) - (b.dayPosition ?? 1e6) || a.trackTitle.localeCompare(b.trackTitle, 'pt-BR');

/** Days of more than one training: each one then says which it is of. */
export const hasSeveralTrainings = (overview: CompanyLearningOverview) => new Set(overview.trackProgress.map(track => track.trainingId)).size > 1;

// Brasília has had no summer time since 2019
const BRASILIA_OFFSET_MS = -3 * 3_600_000;

/** Excel keeps no time zone: an instant is written with the Brasília clock as if it were UTC, whatever the browser's. */
export function excelDate(instant: Date): Date {
  return new Date(instant.getTime() + BRASILIA_OFFSET_MS);
}

/** A calendar day (yyyy-mm-dd) is no instant: it is written as it is. */
export const excelDay = (key: string) => new Date(`${key}T00:00:00Z`);

export function dateOrNull(value: string | null | undefined): Date | null {
  if (!value) return null;
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : excelDate(date);
}

export function columnLetter(column: number): string {
  let result = '';
  for (let n = column; n > 0; n = Math.floor((n - 1) / 26)) {
    result = String.fromCharCode(65 + ((n - 1) % 26)) + result;
  }
  return result;
}
