import { describe, expect, it } from 'vitest';
import type { LearningLessonProgress, LearningParticipantReport, LearningTrackCard, OutcomeGame } from '@/api';
import { dayToShow, doneOn, personTrainings, totalsOf } from './personDays';

const video = (id: string, more: Partial<LearningLessonProgress> = {}): LearningLessonProgress => ({
  id, title: id, description: null, position: 1, durationMilliseconds: 60_000, lastPlaybackPositionMilliseconds: 0, watchedPercentage: 0, isCompleted: false, completedAt: null, ...more,
});
const watched = (id: string, completedAt: string) => video(id, { watchedPercentage: 100, isCompleted: true, completedAt, watchedMilliseconds: 60_000 });
const card = (id: string, more: Partial<LearningTrackCard>): LearningTrackCard => ({
  id, sipatEventId: 's1', sipatTitle: 'SIPAT 2026', title: id, description: null, revisionNumber: 1, lessonCount: 2, completedLessonCount: 0, progressPercentage: 0, ...more,
});
const report: LearningParticipantReport = { participantId: 'p1', loginIdentifier: 'p1', displayName: 'Ana', tracks: [
  { track: card('d1', { dayPosition: 1, dayTitle: 'SIPAT 2026 - Dia 1', completedLessonCount: 2 }), lessons: [watched('a', '2026-12-07T12:00:00Z'), watched('b', '2026-12-08T12:00:00Z'), video('extra', { isBonus: true })] },
  { track: card('d2', { dayPosition: 2, dayTitle: 'Altura' }), lessons: [video('c', { watchedPercentage: 40, watchedMilliseconds: 24_000 }), video('d')] },
  { track: card('solto', { sipatEventId: 's2', sipatTitle: 'Integração' }), lessons: [video('e'), video('f')] },
] };
const game = (trackId: string, outcome: OutcomeGame['outcome']): OutcomeGame => ({ trackId, title: 'Quiz', outcome, stars: 0, score: 0, recordedAt: '2026-12-08T12:00:00Z' });
const games = [game('d1', 'completed'), game('d2', 'skipped'), game('outro-dia', 'completed')];

describe('what a person made of their trainings', () => {
  it('puts each day with its training, its videos that count and its games', () => {
    const { trainings, loose } = personTrainings(report, games, null);
    expect(trainings.map(training => [training.title, training.days.map(day => [day.number, day.title, day.videos.length, day.games.length])])).toEqual([
      ['SIPAT 2026', [['Dia 1', null, 2, 1], ['Dia 2', 'Altura', 2, 1]]], ['Integração', [[null, 'solto', 2, 0]]],
    ]);
    expect(loose).toEqual([games[2]]);
    expect(dayToShow(trainings)).toBe('d2');
    expect(doneOn(trainings[0].days[0])).toBe('2026-12-08T12:00:00Z');
    expect(totalsOf(trainings, loose)).toEqual({ days: 3, daysDone: 1, videos: 6, videosDone: 2, watchedMilliseconds: 144_000, games: 2 });
  });

  it('is of one training only when the page is on it', () => {
    const { trainings, loose } = personTrainings(report, games, 's2');
    expect([trainings.length, loose.length, dayToShow(trainings)]).toEqual([1, 0, 'solto']);
  });
});
