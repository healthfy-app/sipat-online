import { addDays, brasiliaToday } from '../access/dates';
import type { LearningParticipantProgress } from '../api';
import { brasiliaShortDay } from '../lib/format';
import type { DatePeople } from './activity';
import type { ParticipantProgressStatus, ParticipantProgressSummary } from './participantProgress';

export const statusLabels: Record<ParticipantProgressStatus, string> = {
  completed: 'Concluíram todos os dias',
  'in-progress': 'Em andamento',
  'not-started': 'Ainda não iniciaram',
  'no-tracks': 'Não recebem',
  inactive: 'Inativos',
};

/** Rótulo curto, para tabela e planilha (uma pessoa por linha). */
export const statusShortLabels: Record<ParticipantProgressStatus, string> = {
  completed: 'Concluiu',
  'in-progress': 'Em andamento',
  'not-started': 'Não iniciou',
  'no-tracks': 'Não recebe',
  inactive: 'Inativo',
};

export interface ParticipantRow {
  id: string;
  displayName: string;
  loginIdentifier: string;
  isActive: boolean;
  status: ParticipantProgressStatus;
  assignedTrackCount: number;
  completedTrackCount: number;
  lessonCount: number;
  completedLessonCount: number;
  progressPercentage: number;
  watchedMilliseconds: number;
  lastAccessedAt: string | null;
}

export function toParticipantRows(summaries: readonly ParticipantProgressSummary[]): ParticipantRow[] {
  return summaries.map((summary) => ({
    id: summary.participant.id,
    displayName: summary.participant.displayName,
    loginIdentifier: summary.participant.loginIdentifier,
    isActive: summary.participant.isActive,
    status: summary.status,
    assignedTrackCount: summary.assignedTrackCount,
    completedTrackCount: summary.completedTrackCount,
    lessonCount: summary.lessonCount,
    completedLessonCount: summary.completedLessonCount,
    progressPercentage: summary.overallProgressPercentage,
    watchedMilliseconds: summary.tracks.reduce((total, track) => total + Math.max(0, track.watchedMilliseconds ?? 0), 0),
    lastAccessedAt: latest(summary.tracks.map((track) => track.lastAccessedAt)),
  }));
}

/** A data de Brasília em que um dia de treinamento foi concluído (AAAA-MM-DD); nada quando não foi, ou não se sabe quando. */
export function completionDate(track: Pick<LearningParticipantProgress, 'isCompleted' | 'completedAt'>): string | null {
  if (!track.isCompleted || !track.completedAt) return null;
  const date = new Date(track.completedAt);
  return Number.isNaN(date.getTime()) ? null : brasiliaToday(date);
}

/**
 * Pessoas que concluíram pelo menos um dia em cada data de calendário (cada pessoa conta uma vez por data). Preenche as datas sem
 * conclusão entre a primeira e a última, para o eixo do tempo não mentir.
 */
export function completionsByDate(
  participation: readonly LearningParticipantProgress[],
  maxDays = 21,
): DatePeople[] {
  const people = new Map<string, Set<string>>();
  for (const track of participation) {
    const key = completionDate(track);
    if (key) people.set(key, (people.get(key) ?? new Set<string>()).add(track.participantId));
  }
  if (people.size === 0) return [];

  const keys = [...people.keys()].sort();
  const last = keys[keys.length - 1];
  const earliest = addDays(last, 1 - maxDays);

  const series: DatePeople[] = [];
  for (let key = keys[0] > earliest ? keys[0] : earliest; key <= last; key = addDays(key, 1)) {
    series.push({ date: key, people: people.get(key) ?? new Set() });
  }
  return series;
}

/** Quem concluiu pelo menos um dia, cada pessoa uma vez. */
export const peopleWithCompletions = (participation: readonly LearningParticipantProgress[]): ReadonlySet<string> =>
  new Set(participation.filter((track) => track.isCompleted && track.completedAt).map((track) => track.participantId));

export function formatDuration(milliseconds: number): string {
  const minutes = Math.round(milliseconds / 60000);
  if (minutes < 60) return `${minutes} min`;
  return `${Math.floor(minutes / 60)}h${String(minutes % 60).padStart(2, '0')}`;
}

export function formatShortDate(value: string | null): string {
  if (!value) return '—';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return brasiliaShortDay(date);
}

export function parseDateKey(key: string): Date {
  const [year, month, day] = key.split('-').map(Number);
  return new Date(year, month - 1, day);
}

function latest(values: readonly (string | null | undefined)[]): string | null {
  let best: string | null = null;
  let bestTime = -Infinity;
  for (const value of values) {
    if (!value) continue;
    const time = new Date(value).getTime();
    if (Number.isFinite(time) && time > bestTime) {
      best = value;
      bestTime = time;
    }
  }
  return best;
}
