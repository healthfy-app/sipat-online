import type { LearningExperience, LearningTrackCard } from '@/api';
import { trainingEnded, trainingStarted } from '@/access/dates';
import { orderTrainings, type TrainingTiming } from '@/trainings/defaultTraining';
import { partWord } from '@/trainings/partWord';
import { dayLabel, periodLabel, runtime } from '@/trainings/trainingFormat';
import {
  createTrackSlug, getOverallProgress, getRemainingCourseMinutes, getResumeLesson, getTrackPath, getTrackProgress,
  groupTracksByDay, houseLessons, isClosed, opensLine, sortTracksByProgram,
} from './learningHelpers';

/**
 * Where the person is in a training: nothing watched yet, on the way, all watched; or it has not begun; or its period
 * ended with something left to watch (it can still be opened).
 */
export type TrainingState = 'todo' | 'progress' | 'done' | 'soon' | 'ended';

/** A training of the participant: its days put back together, and how far the person is. */
export interface Training extends TrainingTiming {
  title: string;
  /** The cover its card in "Conteúdos" shows; null when it has none. */
  cover: string | null;
  /** Its days, in program order. */
  tracks: LearningTrackCard[];
  /** The next day to open, when nothing open is left to watch: there is nothing to do until then. */
  waiting: LearningTrackCard | null;
  state: TrainingState;
  /** The videos finished, and all of them. */
  watched: number;
  videos: number;
  percentage: number;
  /** "Dia" when it has dates, "Módulo" when it has none. */
  word: 'Dia' | 'Módulo';
  parts: number;
  partsDone: number;
  /** How much of each part was watched, in order (0 to 100). */
  steps: number[];
  /** "09/11 a 13/11", with the year when it is not this one; null when the dates are missing. */
  period: string | null;
  /** "5 dias · 24 vídeos · 1 h 56 min". */
  stats: string;
  /** How far the person is, in a few words: "10 de 24 vídeos", "Tudo assistido", "Começa em 12/12", "Dia 4 abre amanhã". */
  standing: string;
}

/** What each state says on the screen, and what opening the training is called in it. */
export const trainingWords: Record<TrainingState, { state: string; action: string }> = {
  progress: { state: 'Em andamento', action: 'Continuar' },
  todo: { state: 'Para fazer', action: 'Começar' },
  soon: { state: 'Em breve', action: 'Abrir' },
  done: { state: 'Concluído', action: 'Rever' },
  ended: { state: 'Encerrado', action: 'Abrir' },
};

const at = (value: string | null | undefined) => (value ? new Date(value).getTime() : NaN);

/** "1 dia", "6 dias", "2 módulos". */
export const countOf = (count: number, word: string) => `${count} ${word.toLocaleLowerCase('pt-BR')}${count === 1 ? '' : 's'}`;

/** The period as "Conteúdos" writes it; of another year, it says which. */
function describePeriod(startsAt: string, endsAt: string, now: Date): string | null {
  if (Number.isNaN(at(startsAt)) || Number.isNaN(at(endsAt))) return null;
  const period = periodLabel(startsAt, endsAt);
  const year = new Date(startsAt).getUTCFullYear();
  return year === now.getUTCFullYear() || period.includes(String(year)) ? period : `${period} de ${year}`;
}

/** The next day to open, when nothing open is left to watch. */
function waitingFor(tracks: LearningTrackCard[]): LearningTrackCard | null {
  const unfinished = tracks.filter(track => getTrackProgress(track) < 100);
  return unfinished.some(track => !isClosed(track)) ? null
    : [...unfinished].sort((a, b) => (a.opensOn ?? '').localeCompare(b.opensOn ?? ''))[0] ?? null;
}

function stateOf({ tracks, percentage, started, startsAt, endsAt, now }: {
  tracks: LearningTrackCard[]; percentage: number; started: boolean;
  startsAt: string | null | undefined; endsAt: string | null | undefined; now: Date;
}): TrainingState {
  if (percentage >= 100) return 'done';
  if (!Number.isNaN(at(endsAt)) && trainingEnded(endsAt!, now)) return 'ended';
  if (started) return 'progress';
  return (!Number.isNaN(at(startsAt)) && !trainingStarted(startsAt!, now)) || tracks.every(isClosed) ? 'soon' : 'todo';
}

/** How far the person is, in a few words. */
function standingOf({ state, waiting, word, watched, videos, started, startsAt, now }: {
  state: TrainingState; waiting: LearningTrackCard | null; word: Training['word'];
  watched: number; videos: number; started: boolean; startsAt: string; now: Date;
}): string {
  if (state === 'done') return 'Tudo assistido';
  if (state === 'soon') return `Começa em ${dayLabel(startsAt)}`;
  if (waiting) return opensLine(waiting, word, now);
  if (watched > 0) return `${watched} de ${countOf(videos, 'vídeo')}`;
  return started ? 'Começou agora' : 'Não iniciado';
}

function describe(id: string, tracks: LearningTrackCard[], now: Date): Training {
  const { sipatTitle, sipatStartsAt, sipatEndsAt, sipatStatus } = tracks[0];
  const percentage = getOverallProgress(tracks);
  const word = partWord(tracks.map(track => track.dayDate));
  // the days of the program; a training delivered before the days existed has only its parts
  const days = groupTracksByDay(tracks, tracks)?.filter(day => day.position !== null).map(day => day.tracks) ?? tracks.map(track => [track]);
  const steps = days.map(getOverallProgress);
  const videos = tracks.reduce((total, track) => total + track.lessonCount, 0);
  const milliseconds = tracks.reduce((total, track) => total + (track.durationMilliseconds ?? 0), 0);
  const startsAt = sipatStartsAt ?? '';
  const endsAt = sipatEndsAt ?? startsAt;
  const watched = tracks.reduce((total, track) => total + Math.min(track.lessonCount, track.completedLessonCount), 0);
  const started = tracks.some(track => getTrackProgress(track) > 0);
  const waiting = waitingFor(tracks);
  const state = stateOf({ tracks, percentage, started, startsAt: sipatStartsAt, endsAt: sipatEndsAt, now });
  return {
    id, title: sipatTitle ?? 'Treinamento', tracks, waiting, percentage, videos, watched, word, startsAt, endsAt, state,
    status: sipatStatus ?? 'Published',
    hasDays: tracks.some(track => !!track.dayTitle),
    cover: tracks.find(track => track.sipatCoverUrl)?.sipatCoverUrl ?? null,
    parts: days.length,
    steps,
    partsDone: steps.filter(step => step === 100).length,
    period: describePeriod(startsAt, endsAt, now),
    stats: [countOf(days.length, word), countOf(videos, 'vídeo'), milliseconds > 0 && runtime(milliseconds)].filter(Boolean).join(' · '),
    standing: standingOf({ state, waiting, word, watched, videos, started, startsAt, now }),
  };
}

const rank: Record<TrainingState, number> = { progress: 0, todo: 1, soon: 2, done: 3, ended: 3 };

/**
 * The trainings behind the days a participant receives: what is on the way first, then what is to be done, what comes
 * next and what is behind. Only what is out for them counts (a draft or a cancelled training is nobody's yet).
 */
export function groupTrainings(tracks: readonly LearningTrackCard[], now: Date = new Date()): Training[] {
  const byId = new Map<string, LearningTrackCard[]>();
  for (const track of tracks) {
    if (track.sipatStatus === 'Cancelled' || track.sipatStatus === 'Draft') continue;
    byId.set(track.sipatEventId, [...(byId.get(track.sipatEventId) ?? []), track]);
  }
  const trainings = [...byId].map(([id, parts]) => describe(id, sortTracksByProgram(parts), now));
  return orderTrainings(trainings, now).sort((a, b) => rank[a.state] - rank[b.state]);
}

type Named = Pick<Training, 'id' | 'title'>;

/** The page of a training, by its name; two with the same name (or a name without letters) go by their id. */
export function getTrainingPath(training: Named, trainings: readonly Named[]): string {
  const slug = createTrackSlug(training.title);
  const shared = trainings.some(other => other.id !== training.id && createTrackSlug(other.title) === slug);
  return `/learning/treinamentos/${slug && !shared ? slug : training.id}`;
}

/** The training an address names: by its id (a link keeps working when the name changes) or by its name, when only one has it. */
export function findTraining<T extends Named>(value: string, trainings: readonly T[]): T | undefined {
  const named = trainings.filter(training => createTrackSlug(training.title) === value);
  return trainings.find(training => training.id === value) ?? (named.length === 1 ? named[0] : undefined);
}

/** Goes with a link to a video: the day opens with it already playing (where the browser allows it). */
export const playOnArrival = { play: true };

/**
 * The way to the video the training's ball plays: the one to watch now, or the first one once all is watched. Null when
 * the person waits for a day to open.
 */
export function getPlayPath(training: Training, tracks: LearningTrackCard[], experiences: Readonly<Record<string, LearningExperience>>): string | null {
  const resume = getResumePoint(training, tracks, experiences);
  if (resume) return resume.path;
  const open = training.tracks.filter(item => !isClosed(item));
  const track = training.waiting ? undefined : open.find(item => getTrackProgress(item) < 100) ?? open[0];
  if (!track) return null;
  const first = experiences[track.id] && houseLessons(experiences[track.id].lessons)[0];
  return `${getTrackPath(track, tracks)}${first ? `?lesson=${encodeURIComponent(first.id)}` : ''}`;
}

/** Where the person stopped in a training: the video, how much is left of its day, and the way straight to it. */
export function getResumePoint(training: Training, tracks: LearningTrackCard[], experiences: Readonly<Record<string, LearningExperience>>) {
  const open = training.tracks.filter(item => !isClosed(item));
  const track = open.find(item => getTrackProgress(item) > 0 && getTrackProgress(item) < 100)
    ?? open.find(item => getTrackProgress(item) < 100);
  const lessons = track && experiences[track.id]?.lessons;
  const lesson = lessons ? getResumeLesson(lessons) : null;
  if (!track || !lessons || !lesson) return null;
  return {
    track, lesson,
    minutesLeft: getRemainingCourseMinutes(lessons, lesson),
    path: `${getTrackPath(track, tracks)}?lesson=${encodeURIComponent(lesson.id)}`,
  };
}
