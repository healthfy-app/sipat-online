import { ApiError, type LearningLessonProgress, type LearningTrackCard } from '@/api';
import { opensWhen } from '@/trainings/dayOpening';

/** What the side bar says: how far the person is, and how many of what they finished. */
export interface LearningSummary {
  percentage: number;
  completed: number;
  total: number;
  /** What is counted: "treinamento" over all of them, "Dia" or "Módulo" inside one. */
  word: string;
}

export function getTrackDisplayTitle(title: string): string {
  const match = title.match(/^\s*Opção\s+\d+\s*·\s*(.+)$/iu);
  return match ? match[1].trim() : title;
}

export function getTrackArtwork(title: string) {
  const normalizedTitle = title.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  if (/ergonomia|atividade fisica/.test(normalizedTitle)) return 'ergonomics';
  if (/alimentacao|nutricao/.test(normalizedTitle)) return 'nutrition';
  if (/seguranca|comportamento seguro|prevencao/.test(normalizedTitle)) return 'safety';
  if (/higiene mental|saude mental|qualidade do sono/.test(normalizedTitle)) return 'wellbeing';
  if (/habitos de vida|qualidade de vida/.test(normalizedTitle)) return 'habits';
  if (/primeiros socorros|saude/.test(normalizedTitle)) return 'first-aid';
  if (/lideranca/.test(normalizedTitle)) return 'leadership';
  if (/demonstracao|pratica|tecnica/.test(normalizedTitle)) return 'practice';
  return 'course';
}

export const courseCategories = [
  'Saúde física',
  'Alimentação',
  'Segurança',
  'Bem-estar mental',
] as const;

export type CourseCategory = 'all' | typeof courseCategories[number];
export type CourseSort = 'recommended' | 'newest' | 'shortest';
export type TrackWithOptionalCatalogMetadata = LearningTrackCard & {
  assignedAt?: string | null;
  category?: string | null;
  durationMilliseconds?: number | null;
  level?: string | null;
  totalDurationMilliseconds?: number | null;
};

export function getCourseCategory(track: TrackWithOptionalCatalogMetadata): CourseCategory | null {
  const explicitCategory = track.category?.trim().toLocaleLowerCase('pt-BR');
  const explicitMatch = courseCategories.find(
    value => value.toLocaleLowerCase('pt-BR') === explicitCategory,
  );
  if (explicitMatch) {
    return explicitMatch;
  }

  const title = track.title.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('pt-BR');
  if (/alimentacao|nutricao/.test(title)) return 'Alimentação';
  if (/seguranca|prevencao|primeiros socorros/.test(title)) return 'Segurança';
  if (/bem-estar|saude mental|ansiedade|estresse|emocional/.test(title)) return 'Bem-estar mental';
  if (/saude|ergonomia|atividade fisica|postura/.test(title)) return 'Saúde física';
  return null;
}

export function getTrackDuration(track: TrackWithOptionalCatalogMetadata): number | null {
  const duration = track.totalDurationMilliseconds ?? track.durationMilliseconds;
  return typeof duration === 'number' && Number.isFinite(duration) && duration > 0
    ? duration
    : null;
}

export function getTrackDate(track: TrackWithOptionalCatalogMetadata): number | null {
  if (!track.assignedAt) {
    return null;
  }
  const date = Date.parse(track.assignedAt);
  return Number.isFinite(date) ? date : null;
}

export function getTrackMetadata(track: TrackWithOptionalCatalogMetadata): string {
  const videoLabel = `${track.lessonCount} ${track.lessonCount === 1 ? 'vídeo' : 'vídeos'}`;
  const duration = getTrackDuration(track);
  const level = track.level?.trim();
  return [videoLabel, duration ? formatCourseDuration(duration) : null, level || null]
    .filter(Boolean)
    .join(' · ');
}

export function formatCourseDuration(milliseconds: number): string {
  const minutes = Math.ceil(milliseconds / 60_000);
  if (minutes >= 60) {
    const hours = Math.floor(minutes / 60);
    const remainingMinutes = minutes % 60;
    return remainingMinutes > 0 ? `${hours} h ${remainingMinutes} min` : `${hours} h`;
  }
  return `${minutes} min`;
}

/** The videos that count for progress: an extra (YouTube or Vimeo) is never one of them. */
export function houseLessons(lessons: LearningLessonProgress[]): LearningLessonProgress[] {
  return lessons.filter(lesson => !lesson.isBonus);
}

export function getResumeLesson(allLessons: LearningLessonProgress[]): LearningLessonProgress | null {
  const lessons = houseLessons(allLessons);
  return lessons.find(lesson => !lesson.isCompleted &&
    (lesson.lastPlaybackPositionMilliseconds > 0 || lesson.watchedPercentage > 0))
    ?? lessons.find(lesson => !lesson.isCompleted)
    ?? null;
}

export function getRemainingCourseMinutes(
  lessons: LearningLessonProgress[],
  currentLesson: LearningLessonProgress,
): number | null {
  const remainingMilliseconds = lessons.reduce((total, lesson) => {
    if (lesson.isCompleted || lesson.isBonus) {
      return total;
    }
    return total + Math.max(
      0,
      lesson.durationMilliseconds - (lesson.id === currentLesson.id
        ? lesson.lastPlaybackPositionMilliseconds
        : 0),
    );
  }, 0);
  return remainingMilliseconds > 0 ? Math.ceil(remainingMilliseconds / 60_000) : null;
}

/** A day that has not opened yet: its name and when it opens are all there is of it. The server says which ones are. */
export function isClosed(track: LearningTrackCard): boolean {
  return track.isLocked === true && !!track.opensOn;
}

/** "Dia 4 abre amanhã", of a day still to come. */
export function opensLine(track: LearningTrackCard, word: string, now: Date = new Date()): string {
  const name = track.dayPosition ? `${word} ${track.dayPosition}` : getTrackDisplayTitle(track.dayTitle ?? track.title);
  return `${name} abre ${opensWhen(track.opensOn ?? '', now)}`;
}

export function getTrackPath(track: LearningTrackCard, tracks: LearningTrackCard[]): string {
  const slug = createTrackSlug(track.title);
  const duplicateTitle = tracks.some(
    (candidate) => candidate.id !== track.id && createTrackSlug(candidate.title) === slug,
  );
  return `/learning/tracks/${duplicateTitle ? track.id : slug}`;
}

export function getTrackProgress(track: LearningTrackCard): number {
  if (track.lessonCount <= 0) {
    return 0;
  }
  return track.completedLessonCount === track.lessonCount
    ? 100
    : Math.min(99, Math.max(0, track.progressPercentage));
}

/**
 * The number shown as the progress of a day: the videos finished out of its videos, the same count the company's
 * reports use. (How far into a video the person is shows on the video itself.)
 */
export function getTrackShare(track: LearningTrackCard): number {
  if (track.lessonCount <= 0) {
    return 0;
  }
  return track.completedLessonCount >= track.lessonCount
    ? 100
    : Math.min(99, Math.max(0, Math.round(track.completedLessonCount * 100 / track.lessonCount)));
}

/** Where to start: never an extra on its own, unless the day has nothing else. */
export function getNextLesson(allLessons: LearningLessonProgress[]): LearningLessonProgress | null {
  const lessons = houseLessons(allLessons);
  return lessons.find((lesson) => !lesson.isCompleted && lesson.watchedPercentage > 0)
    ?? lessons.find((lesson) => !lesson.isCompleted)
    ?? lessons[0]
    ?? allLessons[0]
    ?? null;
}

export function getOverallProgress(tracks: LearningTrackCard[]): number {
  const totalLessons = tracks.reduce(
    (total, track) => total + Math.max(0, track.lessonCount),
    0,
  );
  if (totalLessons === 0) {
    return 0;
  }

  // videos finished out of all the videos, as in the company's reports
  const completedLessons = tracks.reduce(
    (total, track) => total + Math.min(Math.max(0, track.lessonCount), Math.max(0, track.completedLessonCount)),
    0,
  );
  return completedLessons >= totalLessons
    ? 100
    : Math.min(99, Math.round(completedLessons * 100 / totalLessons));
}

/** An address that names a day by its id (two days with the same name, an old link), not by its name. */
export const isTrackId = (routeValue: string) => /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(routeValue);
export function resolveAssignedTrackId(routeValue: string, tracks: LearningTrackCard[]): string {
  if (isTrackId(routeValue)) {
    return routeValue;
  }

  const matches = tracks.filter((track) => createTrackSlug(track.title) === routeValue);
  return matches.length === 1 ? matches[0].id : routeValue;
}

export function createTrackSlug(title: string): string {
  return title
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
}

export function formatDuration(milliseconds: number): string {
  const totalSeconds = Math.floor(milliseconds / 1000);
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  return hours > 0
    ? `${hours}:${minutes.toString().padStart(2, '0')}:${seconds.toString().padStart(2, '0')}`
    : `${minutes}:${seconds.toString().padStart(2, '0')}`;
}

export function getLearningErrorMessage(error: unknown): string {
  if (error instanceof ApiError && error.status === 503) {
    return 'A reprodução de vídeos não está configurada neste ambiente.';
  }

  return error instanceof Error ? error.message : 'Não foi possível concluir a solicitação. Tente novamente.';
}

export interface DayGroup {
  key: string;
  /** 1-based position in the program; null for courses that are not part of a day. */
  position: number | null;
  title: string;
  tracks: LearningTrackCard[];
  completed: number;
  total: number;
  percentage: number;
}

/**
 * Groups courses by the day of the SIPAT program they belong to, in program order. `visible` are the
 * courses that pass the filters; progress counts every course of the day so filtering does not change it.
 * Returns null when no course has a day, and the page keeps its plain list.
 */
export function groupTracksByDay(visible: LearningTrackCard[], all: LearningTrackCard[]): DayGroup[] | null {
  if (!all.some(track => track.dayTitle)) return null;
  const keyOf = (track: LearningTrackCard) => (track.dayTitle ? `${track.dayPosition ?? 0}|${track.dayTitle}` : 'none');
  const groups = new Map<string, DayGroup>();
  for (const track of all) {
    const key = keyOf(track);
    const group = groups.get(key) ?? {
      key, position: track.dayTitle ? track.dayPosition ?? null : null,
      title: track.dayTitle ?? 'Outros cursos', tracks: [], completed: 0, total: 0, percentage: 0,
    };
    group.total += 1;
    group.completed += getTrackProgress(track) === 100 ? 1 : 0;
    group.percentage += getTrackProgress(track);
    groups.set(key, group);
  }
  for (const group of groups.values()) group.percentage = Math.round(group.percentage / group.total);
  for (const track of visible) groups.get(keyOf(track))?.tracks.push(track);
  return [...groups.values()]
    .filter(group => group.tracks.length > 0)
    .map(group => ({ ...group, tracks: [...group.tracks].sort((a, b) => (a.coursePosition ?? 0) - (b.coursePosition ?? 0)) }))
    .sort((a, b) => (a.position ?? Number.MAX_SAFE_INTEGER) - (b.position ?? Number.MAX_SAFE_INTEGER));
}

/**
 * Orders courses as the SIPAT program does (day, then course in the day); courses that belong to no
 * day keep their original order after them. Without any day the list is returned as it came.
 */
export function sortTracksByProgram(tracks: LearningTrackCard[]): LearningTrackCard[] {
  if (!tracks.some(track => track.dayTitle)) return tracks;
  const rank = (track: LearningTrackCard) => (track.dayTitle ? track.dayPosition ?? 0 : Number.MAX_SAFE_INTEGER);
  return tracks
    .map((track, index) => ({ track, index }))
    .sort((a, b) => rank(a.track) - rank(b.track)
      || (a.track.coursePosition ?? 0) - (b.track.coursePosition ?? 0) || a.index - b.index)
    .map(item => item.track);
}

/** A short, warm line for where the participant is — from "not started" to "done". */
export function getMotivation(percentage: number): string {
  if (percentage >= 100) return 'Missão cumprida! Cada vídeo assistido deixa o trabalho mais seguro.';
  if (percentage >= 75) return 'Falta pouco! Mais um passo e você conclui.';
  if (percentage >= 50) return 'Mais da metade! Você está no ritmo certo.';
  if (percentage >= 25) return 'Ótimo começo! Continue, um vídeo de cada vez.';
  if (percentage > 0) return 'Você já começou, e isso é o mais difícil. Siga em frente!';
  return 'Ainda não começou? Sem pressa: o primeiro vídeo é curto e você pausa quando quiser.';
}
