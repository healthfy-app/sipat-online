import type { CourseModulePlacement, GameModule, PlatformCourse, PlatformCourseVideo } from '../api';
import { gameTypeOptions } from '../gamificationGames';

/** A game that pauses a video at a given moment, with its module already resolved and its turn in the video's own list. */
export interface PreviewCheckpoint { id: string; index: number; timeMilliseconds: number; module: GameModule }

export type TrackItem =
  | { kind: 'video'; key: string; title: string; video: PlatformCourseVideo; videoIndex: number; checkpoints: PreviewCheckpoint[] }
  | { kind: 'activity'; key: string; title: string; module: GameModule; afterVideoCount: number; opensLessonId: string | null; opensLessonTitle: string | null };

/** A game's place in a training, as saved. */
export type GamePlace = Pick<CourseModulePlacement, 'afterVideoCount' | 'opensLessonId'>;

/**
 * Where games really are: how many videos come before each, and the título it opens, if any. Any título after the first
 * one can be opened by a game, even with no videos yet; what comes before every video is of the first.
 */
export function placing(course: PlatformCourse) {
  const lessons = courseLessons(course);
  const firstVideos = lessons.map((lesson) => course.videos.findIndex((video) => lesson.videoIds.includes(video.id)));
  // in their order; one with no videos starts where the next one that has them does
  const starts = lessons.map((lesson, index) => ({
    lesson, slot: firstVideos.slice(index).find((slot) => slot >= 0) ?? course.videos.length,
  })).slice(1);
  const of = (placement: GamePlace) => {
    const start = starts.find((item) => item.lesson.id === placement.opensLessonId);
    return { slot: start?.slot ?? Math.min(placement.afterVideoCount, course.videos.length), opens: start?.lesson };
  };
  return { starts, of };
}

/**
 * Builds the learner's sequence: activities placed "after N videos" sit between the videos,
 * the same order the participant will experience.
 */
export function buildTrack(course: PlatformCourse, modules: GameModule[]): TrackItem[] {
  const moduleById = new Map(modules.map((module) => [module.id, module]));
  const lastSlot = course.videos.length;
  const { starts, of } = placing(course);
  const turnOf = (lessonId: string | null) => starts.findIndex((start) => start.lesson.id === lessonId);

  const activitiesAt = (slot: number) =>
    course.modules.flatMap((placement, placementIndex) => {
      const place = of(placement);
      const module = moduleById.get(placement.moduleId);
      if (place.slot !== slot || !module) return [];
      return [{
        kind: 'activity' as const,
        key: `activity-${placementIndex}-${module.id}`,
        title: module.title,
        module,
        afterVideoCount: slot,
        opensLessonId: place.opens?.id ?? null,
        opensLessonTitle: place.opens?.title ?? null,
      }];
      // at the same place, the games closing a título come before the ones opening the next, and those título by título
    }).sort((a, b) => turnOf(a.opensLessonId) - turnOf(b.opensLessonId));

  const items: TrackItem[] = [];
  course.videos.forEach((video, videoIndex) => {
    items.push(...activitiesAt(videoIndex));
    const checkpoints = video.checkpoints.flatMap((checkpoint, index) => {
      const module = moduleById.get(checkpoint.moduleId);
      return module ? [{ id: `${video.id}-${index}-${module.id}`, index, timeMilliseconds: checkpoint.timeMilliseconds, module }] : [];
    });
    items.push({ kind: 'video', key: `video-${video.id}`, title: video.title, video, videoIndex, checkpoints });
  });
  items.push(...activitiesAt(lastSlot));
  return items;
}

/** The index of an activity's placement in `course.modules`, from its key in the track. */
export function placementOf(item: Extract<TrackItem, { kind: 'activity' }>): number {
  return Number(/^activity-(\d+)-/.exec(item.key)?.[1] ?? -1);
}

export function gameTypeLabel(module: GameModule): string {
  return gameTypeOptions.find((option) => option.value === module.gameType)?.label ?? 'Atividade';
}

export interface LessonGroup {
  id: string;
  title: string;
  description: string | null;
  items: TrackItem[];
}

/** Aulas do treinamento; treinamentos sem `lessons` (respostas antigas) viram uma única "Título 1". */
export function courseLessons(course: PlatformCourse) {
  if (course.lessons && course.lessons.length > 0) return course.lessons;
  return course.videos.length > 0
    ? [{ id: course.id, title: 'Título 1', description: null, videoIds: course.videos.map((video) => video.id) }]
    : [];
}

/**
 * The título a game belongs to, as the days are delivered: the one it opens, or else the one of the video right
 * before it, and the first one for a game that comes before every video.
 */
export function lessonAt(course: PlatformCourse, place: GamePlace) {
  const lessons = courseLessons(course);
  const { opens } = placing(course).of(place);
  if (opens) return opens;
  const before = course.videos[Math.min(place.afterVideoCount, course.videos.length) - 1];
  return (before && lessons.find((lesson) => lesson.videoIds.includes(before.id))) ?? lessons[0];
}

/**
 * Agrupa a trilha por aula, como o servidor entrega os dias: uma atividade fica na aula do vídeo que vem logo antes
 * dela (a atividade "depois do vídeo N" é do dia que tem o vídeo N), a que abre um dia fica nele, e uma atividade antes
 * do primeiro vídeo fica na primeira aula, mesmo sem vídeos. Assim ela não troca de aula quando se põe ou tira um vídeo de uma aula vazia.
 */
export function groupTrackByLesson(course: PlatformCourse, track: TrackItem[]): LessonGroup[] {
  const lessons = courseLessons(course);
  const lessonOfVideo = new Map<string, string>();
  lessons.forEach((lesson) => lesson.videoIds.forEach((id) => lessonOfVideo.set(id, lesson.id)));
  const groups = lessons.map((lesson) => ({ id: lesson.id, title: lesson.title, description: lesson.description, items: [] as TrackItem[] }));
  const byId = new Map(groups.map((group) => [group.id, group]));
  const firstId = groups[0]?.id;

  track.forEach((item, index) => {
    let lessonId: string | undefined;
    if (item.kind === 'video') lessonId = lessonOfVideo.get(item.video.id);
    else if (item.opensLessonId) lessonId = item.opensLessonId;
    else {
      const previous = track.slice(0, index).reverse().find((candidate) => candidate.kind === 'video');
      lessonId = previous?.kind === 'video' ? lessonOfVideo.get(previous.video.id) : firstId;
    }
    (byId.get(lessonId ?? firstId ?? '') ?? groups[0])?.items.push(item);
  });
  return groups;
}

/** The games between the videos and the ones that stop a video. */
export const gamesIn = (items: LessonGroup['items']) => items.reduce((total, item) => total + (item.kind === 'activity' ? 1 : item.checkpoints.length), 0);
