import { describe, expect, it } from 'vitest';
import type { GameModule, PlatformCourse } from '@/api';
import { moveActivity, removeActivity } from './activityMoves';
import { buildTrack, groupTrackByLesson } from './courseTrack';

const game = { id: 'g', title: 'Caça aos riscos' } as GameModule;
const video = (id: string) => ({ id, title: `Vídeo ${id}`, checkpoints: [] });
const course = (lessons: { id: string; videoIds: string[] }[], afterVideoCount: number) => ({
  id: 'c',
  videos: lessons.flatMap(lesson => lesson.videoIds.map(video)),
  lessons: lessons.map(lesson => ({ ...lesson, title: lesson.id, description: null })),
  modules: [{ moduleId: 'g', afterVideoCount }],
}) as unknown as PlatformCourse;
const shape = (training: PlatformCourse) =>
  groupTrackByLesson(training, buildTrack(training, [game])).map(group => group.items.map(item => (item.kind === 'video' ? item.video.id : 'jogo')));

describe('the Títulos of a training, as the server delivers its days', () => {
  it('keeps a game after the last video of a Título at the end of that Título', () => {
    expect(shape(course([{ id: 'Aula 1', videoIds: ['A'] }, { id: 'Aula 2', videoIds: ['B'] }], 1))).toEqual([['A', 'jogo'], ['B']]);
  });

  it('keeps a game before the first video in the first Título, even with no videos in it', () => {
    expect(shape(course([{ id: 'Aula 1', videoIds: [] }, { id: 'Aula 2', videoIds: ['B'] }], 0))).toEqual([['jogo'], ['B']]);
  });
});

describe('moving the activities of a training', () => {
  // two games before the first video, as after the videos they came after were taken out
  const training = {
    ...course([{ id: 'Aula 1', videoIds: ['A', 'B'] }], 0),
    modules: [{ moduleId: 'g1', afterVideoCount: 0 }, { moduleId: 'g2', afterVideoCount: 0 }],
  } as PlatformCourse;

  it('past another game changes turns, past a video changes place, and stops at the ends', () => {
    expect(moveActivity(training, 0, 1)).toEqual([{ moduleId: 'g2', afterVideoCount: 0 }, { moduleId: 'g1', afterVideoCount: 0 }]);
    expect(moveActivity(training, 1, 1)).toEqual([{ moduleId: 'g1', afterVideoCount: 0 }, { moduleId: 'g2', afterVideoCount: 1 }]);
    expect(moveActivity(training, 0, -1)).toBeNull();
  });

  it('takes one out and keeps the others where they are', () => {
    expect(removeActivity(training, 0)).toEqual([{ moduleId: 'g2', afterVideoCount: 0 }]);
  });
});

describe('a game that opens a day', () => {
  const lessons = [{ id: 'Aula 1', videoIds: ['A'] }, { id: 'Aula 2', videoIds: ['B', 'C'] }];
  const at = (...modules: PlatformCourse['modules']) => ({ ...course(lessons, 0), modules }) as PlatformCourse;
  const closes = { moduleId: 'g', afterVideoCount: 1 };
  const opens = { moduleId: 'g', afterVideoCount: 1, opensLessonId: 'Aula 2' };

  it('shows in that day, after the games that close the one before', () => {
    const training = at(opens, { moduleId: 'h', afterVideoCount: 1 });
    const games = [game, { id: 'h', title: 'Outro' } as GameModule];
    expect(groupTrackByLesson(training, buildTrack(training, games))
      .map(group => group.items.map(item => (item.kind === 'video' ? item.video.id : item.module.id))))
      .toEqual([['A', 'h'], ['g', 'B', 'C']]);
  });

  it('crosses into the next day one step at a time, and comes back the same way', () => {
    const down = moveActivity(at(closes), 0, 1)!;
    expect(down).toStrictEqual([opens]);
    expect(shape(at(...down))).toEqual([['A'], ['jogo', 'B', 'C']]);
    const further = moveActivity(at(...down), 0, 1)!;
    expect(further).toStrictEqual([{ moduleId: 'g', afterVideoCount: 2 }]);
    expect(moveActivity(at(...further), 0, -1)).toStrictEqual([opens]);
    expect(moveActivity(at(opens), 0, -1)).toStrictEqual([closes]);
  });

  it('keeps opening its day when another game is taken out', () => {
    expect(removeActivity(at(closes, opens), 0)).toEqual([opens]);
  });
});

describe('a day with no videos yet', () => {
  const lessons = [{ id: 'Aula 1', videoIds: ['A'] }, { id: 'Aula 2', videoIds: [] }, { id: 'Aula 3', videoIds: ['B'] }, { id: 'Aula 4', videoIds: [] }];
  const at = (...modules: PlatformCourse['modules']) => ({ ...course(lessons, 0), modules }) as PlatformCourse;
  const inside = (id: string, afterVideoCount: number) => ({ moduleId: 'g', afterVideoCount, opensLessonId: id });

  it('shows the games that are in it, and another game moving leaves them there', () => {
    const training = at(inside('Aula 2', 1), { moduleId: 'h', afterVideoCount: 0 });
    expect(shape(training)).toEqual([['A'], ['jogo'], ['B'], []]);
    expect(moveActivity(training, 1, 1)).toStrictEqual([{ moduleId: 'h', afterVideoCount: 1 }, inside('Aula 2', 1)]);
  });

  it('is a step of the way of a game, going and coming back', () => {
    const steps = [{ moduleId: 'g', afterVideoCount: 0 }, { moduleId: 'g', afterVideoCount: 1 }, inside('Aula 2', 1), inside('Aula 3', 1),
      { moduleId: 'g', afterVideoCount: 2 }, inside('Aula 4', 2)];
    steps.slice(1).forEach((next, index) => {
      expect(moveActivity(at(steps[index]), 0, 1)).toStrictEqual([next]);
      expect(moveActivity(at(next), 0, -1)).toStrictEqual([steps[index]]);
    });
    expect(moveActivity(at(steps[0]), 0, -1)).toBeNull();
    expect(moveActivity(at(steps[steps.length - 1]), 0, 1)).toBeNull();
  });
});
