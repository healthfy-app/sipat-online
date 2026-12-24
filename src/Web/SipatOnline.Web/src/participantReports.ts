import { brasiliaToday } from './access/dates';
import type { LearningParticipantProgress, LearningParticipantReport, ParticipantAccount } from './api';
import { brasiliaMoment } from './lib/format';
import { csv } from './lib/csv';
import { slug } from './lib/fileName';

/** 5025000 ms -> "1h23m", com os minutos marcados, para a planilha. */
export function formatWatchTime(milliseconds: number | undefined): string {
  const minutes = Math.round((milliseconds ?? 0) / 60000);
  return `${Math.floor(minutes / 60)}h${String(minutes % 60).padStart(2, '0')}m`;
}

export function formatReportDate(value: string | null | undefined): string {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  return brasiliaMoment(date);
}

/** Relatório da empresa: uma linha por pessoa e trilha (inclui quem ainda não recebeu trilha). */
export function companyReportCsv(
  participants: readonly ParticipantAccount[],
  participation: readonly LearningParticipantProgress[],
): string {
  const header = ['Login', 'Nome', 'Conta', 'Dia', 'Vídeos', 'Vídeos concluídos', 'Tempo assistido', 'Progresso', 'Data de conclusão', 'Último acesso'];
  // the days of each person are put together once: reading every row again for each person froze the page of a large company
  const daysOf = new Map<string, LearningParticipantProgress[]>();
  for (const row of participation) {
    const days = daysOf.get(row.participantId);
    if (days) days.push(row); else daysOf.set(row.participantId, [row]);
  }
  const rows = participants.flatMap((participant) => {
    const tracks = daysOf.get(participant.id);
    const account = participant.isActive ? 'Ativo' : 'Inativo';
    if (!tracks) {
      return [[participant.loginIdentifier, participant.displayName, account, '', 0, 0, formatWatchTime(0), '0%', '', '']];
    }
    return tracks.map((track) => [
      participant.loginIdentifier, participant.displayName, account, track.trackTitle,
      track.lessonCount, track.completedLessonCount, formatWatchTime(track.watchedMilliseconds),
      `${track.progressPercentage}%`, formatReportDate(track.completedAt), formatReportDate(track.lastAccessedAt),
    ]);
  });
  return `${csv([header, ...rows])}\r\n`;
}

/** Relatório da pessoa: uma linha por vídeo de cada trilha. */
export function participantReportCsv(report: LearningParticipantReport): string {
  const header = ['Login', 'Nome', 'Dia', 'Posição', 'Vídeo', 'Duração', 'Tempo assistido', 'Assistido', 'Situação', 'Concluído em'];
  const rows = report.tracks.flatMap((experience) => experience.lessons.map((lesson) => [
    report.loginIdentifier, report.displayName, experience.track.title, lesson.sectionTitle ?? '', lesson.title,
    formatWatchTime(lesson.durationMilliseconds), formatWatchTime(lesson.watchedMilliseconds),
    `${lesson.watchedPercentage}%`, lesson.isCompleted ? 'Concluído' : lesson.watchedPercentage > 0 ? 'Em andamento' : 'Não iniciado',
    formatReportDate(lesson.completedAt),
  ]));
  return `${csv([header, ...rows])}\r\n`;
}

export function reportFileName(prefix: string): string {
  const name = slug(prefix);
  return `relatorio-${name || 'participantes'}-${brasiliaToday()}.csv`;
}
