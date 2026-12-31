import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { PlaybackQualitySummary } from '@/api';
import { observedCompany } from '@/test/observedCompany';
import { createObserverDoor } from './observerDoor';

let company: ReturnType<typeof observedCompany>;
beforeEach(() => { company = observedCompany(); vi.stubGlobal('fetch', company.server); });
afterEach(() => { vi.unstubAllGlobals(); });

describe('observer door', () => {
  it('only reads, whatever is done in the trainings', async () => {
    const { days, playback, games, likes, comments } = createObserverDoor();
    const [first] = company.day.lessons;
    await days.home();
    await days.list();
    await days.day('track-1');
    playback.prepare();
    const { sessionId } = await playback.open('track-1', first.id);
    await playback.saveRange('track-1', first, { sessionId, startMilliseconds: 0, endMilliseconds: 50_000, positionMilliseconds: 50_000 });
    await playback.savePosition('track-1', first, 60_000);
    await playback.sendQuality('track-1', {} as PlaybackQualitySummary);
    await games.list('track-1');
    await games.saveOutcome('track-1', 'game-1', 'completed', { result: { score: 10, stars: 3 } });
    await games.saveReaction('track-1', 'game-1', true, 'module-1');
    await likes.of('track-1', first.id);
    await likes.save('track-1', first.id, true);
    await likes.saveFeedback('track-1', first.id, 'Muito bom');
    await likes.mine();
    await comments.list('track-1', first.id);
    await comments.replies(7, 8);

    expect(comments.writing).toBeNull();
    expect(company.asked.length).toBeGreaterThan(0);
    expect(company.asked.filter(({ method, path }) => method !== 'GET' || !path.startsWith('/api/admin/observation/'))).toEqual([]);
  });

  it('finishes a video at the farthest point reached, and moves the day with it', async () => {
    const { days, playback } = createObserverDoor();
    const [first, second] = company.day.lessons;

    // straight to the end, without watching the middle
    expect(await playback.savePosition('track-1', first, 100_000)).toMatchObject({ watchedPercentage: 100, isCompleted: true });
    expect(await playback.savePosition('track-1', first, 0)).toMatchObject({ watchedPercentage: 100, isCompleted: true, lastPlaybackPositionMilliseconds: 0 });
    // back from the middle: the farthest point is the end of the stretch, not where the player is
    expect(await playback.saveRange('track-1', second, { sessionId: 'observer-1', startMilliseconds: 0, endMilliseconds: 40_000, positionMilliseconds: 5_000 }))
      .toMatchObject({ watchedPercentage: 40, isCompleted: false, completedAt: null });

    const home = await days.home();
    expect(home.tracks).toEqual([expect.objectContaining({ completedLessonCount: 1, progressPercentage: 70 })]);
    expect((await days.list())[0]).toEqual(home.tracks[0]);
    expect((await days.day('track-1')).lessons.map(lesson => lesson.isCompleted)).toEqual([true, false]);
  });

  it('keeps the like and the game of the visit over what the company has', async () => {
    const { games, likes } = createObserverDoor();

    expect(await likes.save('track-1', 'lesson-1', true)).toEqual({ liked: true, count: 4, comment: null });
    expect(await likes.saveFeedback('track-1', 'lesson-1', 'Muito bom')).toEqual({ liked: true, count: 4, comment: 'Muito bom' });
    expect(await likes.mine()).toEqual([expect.objectContaining({ lessonId: 'lesson-1', liked: true, comment: 'Muito bom' })]);
    expect(await likes.save('track-1', 'lesson-1', false)).toEqual({ liked: false, count: 3, comment: null });
    expect(await likes.mine()).toEqual([]);

    await games.saveOutcome('track-1', 'game-1', 'completed', {});
    await games.saveOutcome('track-1', 'game-1', 'skipped', {});
    expect((await games.list('track-1')).map(game => game.outcome)).toEqual(['completed']);
  });

  it('starts another visit with nothing done', async () => {
    const before = createObserverDoor();
    await before.playback.savePosition('track-1', company.day.lessons[0], 100_000);
    await before.likes.save('track-1', 'lesson-1', true);
    await before.games.saveOutcome('track-1', 'game-1', 'completed', {});

    const { days, games, likes } = createObserverDoor();
    expect((await days.home()).tracks[0]).toMatchObject({ completedLessonCount: 0, progressPercentage: 0 });
    expect(await likes.of('track-1', 'lesson-1')).toEqual({ liked: false, count: 3, comment: null });
    expect((await games.list('track-1'))[0].outcome).toBeNull();
  });
});
