import type { CourseModulePlacement, PlatformCourse } from '../api';
import { placing } from './courseTrack';

type Step = { kind: 'video' } | { kind: 'lesson'; id: string } | { kind: 'activity'; index: number };

/**
 * The participant's path (videos, the start of each título after the first, and activities by their placement) after
 * one activity moves a step; null at an end. The start of a título is a step: that is how a game crosses into a day.
 */
function movedSteps(course: PlatformCourse, placementIndex: number, delta: -1 | 1): Step[] | null {
  const { starts, of } = placing(course);
  const places = course.modules.map(of);
  // the order the participant gets them in: by place, then in the training's order
  const steps: Step[] = [];
  const at = (slot: number, opens?: string) => places.forEach((place, index) => {
    if (place.slot === slot && place.opens?.id === opens) steps.push({ kind: 'activity', index });
  });
  for (let slot = 0; slot <= course.videos.length; slot++) {
    at(slot);
    // more than one when a título has no videos
    starts.filter(start => start.slot === slot).forEach(({ lesson }) => {
      steps.push({ kind: 'lesson', id: lesson.id });
      at(slot, lesson.id);
    });
    if (slot < course.videos.length) steps.push({ kind: 'video' });
  }
  const from = steps.findIndex(step => step.kind === 'activity' && step.index === placementIndex);
  const to = from + delta;
  if (from < 0 || to < 0 || to >= steps.length) return null;
  [steps[from], steps[to]] = [steps[to], steps[from]];
  return steps;
}

/**
 * The training's activities after one moves a step in the participant's order: past a video it changes place (before
 * or after that video), past the start of a título it opens that título or goes back to closing the one before, past
 * another activity the two change turns. Null when it is already at that end.
 */
export function moveActivity(course: PlatformCourse, placementIndex: number, delta: -1 | 1): CourseModulePlacement[] | null {
  const steps = movedSteps(course, placementIndex, delta);
  if (!steps) return null;
  // written back in the new order, each after as many videos as come before it
  let videos = 0;
  let opens: string | null = null;
  const placements: CourseModulePlacement[] = [];
  for (const step of steps) {
    if (step.kind === 'video') { videos++; opens = null; }
    else if (step.kind === 'lesson') opens = step.id;
    else placements.push({ moduleId: course.modules[step.index].moduleId, afterVideoCount: videos, ...(opens ? { opensLessonId: opens } : {}) });
  }
  return placements;
}

/**
 * Where each placement is in the list that `moveActivity` gives: the activities are written back in the participant's
 * order, so a placement can change its index there even when it is another one that moved.
 */
export function placementsAfterMove(course: PlatformCourse, placementIndex: number, delta: -1 | 1): ((index: number) => number) | null {
  const steps = movedSteps(course, placementIndex, delta);
  if (!steps) return null;
  const order = steps.flatMap(step => (step.kind === 'activity' ? [step.index] : []));
  return index => order.indexOf(index);
}

/** The training's activities without one placement; the others stay where they are. */
export function removeActivity(course: PlatformCourse, placementIndex: number): CourseModulePlacement[] {
  return course.modules.filter((_, index) => index !== placementIndex)
    .map(placement => ({ ...placement, afterVideoCount: Math.min(placement.afterVideoCount, course.videos.length) }));
}
