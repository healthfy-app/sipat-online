import { describe, expect, it } from 'vitest';
import type { LearningParticipantProgress } from '../api';
import { standingOf } from './whereAreThey';

const TODAY = '2026-12-09';
function day(person: string, position: number, opensOn: string, how: 'done' | 'started' | 'nothing'): LearningParticipantProgress {
  return {
    participantId: person, loginIdentifier: person, displayName: person, trackId: `d${position}`, trackTitle: `SIPAT - Dia ${position}`,
    assignedAt: '2026-12-01T00:00:00Z', lessonCount: 4, completedLessonCount: how === 'done' ? 4 : how === 'started' ? 1 : 0,
    progressPercentage: how === 'done' ? 100 : how === 'started' ? 30 : 0, isCompleted: how === 'done',
    sipatEventId: 'sipat', dayPosition: position, opensOn,
  };
}
// three days: two open (07 and 09/12), the third opens on 10/12
const week = (person: string, first: 'done' | 'started' | 'nothing', second: 'done' | 'started' | 'nothing') =>
  [day(person, 1, '2026-12-07', first), day(person, 2, '2026-12-09', second), day(person, 3, '2026-12-10', 'nothing')];

describe('how a training stands today', () => {
  const rows = [
    ...week('ana', 'done', 'done'),
    ...week('bia', 'done', 'started'),
    ...week('caio', 'started', 'nothing'),
    ...week('davi', 'nothing', 'nothing'),
  ];

  it('splits the people into up to date, with a day open to finish, and not started', () => {
    const standing = standingOf(rows, TODAY);
    expect(standing.phase).toBe('running');
    expect([...standing.upToDate]).toEqual(['ana']);
    expect([...standing.behind].sort()).toEqual(['bia', 'caio']);
    expect([...standing.notStarted]).toEqual(['davi']);
    expect([...standing.started]).toEqual(['ana', 'bia', 'caio']);
    expect([...standing.completed]).toEqual([]);
    expect(standing.people).toBe(4);
  });

  it('says who did each day, and which days are still closed', () => {
    const days = standingOf(rows, TODAY).days.map(({ name, closed, people, done, started, notStarted }) =>
      ({ name, closed, people, done: [...done], started: [...started], notStarted: [...notStarted] }));
    expect(days).toEqual([
      { name: 'Dia 1', closed: false, people: 4, done: ['ana', 'bia'], started: ['caio'], notStarted: ['davi'] },
      { name: 'Dia 2', closed: false, people: 4, done: ['ana'], started: ['bia'], notStarted: ['caio', 'davi'] },
      { name: 'Dia 3', closed: true, people: 4, done: [], started: [], notStarted: ['ana', 'bia', 'caio', 'davi'] },
    ]);
  });

  it('keeps the steps of where each person is', () => {
    expect(standingOf(rows, TODAY).steps.map(step => [step.label, step.people.size])).toEqual([
      ['Não começaram', 1], ['Estão no Dia 1', 1], ['Estão no Dia 2', 1], ['Esperando o Dia 3 abrir, em 10/12', 1], ['Concluíram', 0],
    ]);
  });

  it('tells the phase: before any day opens, and once all are open', () => {
    expect(standingOf(rows, '2026-12-01').phase).toBe('before');
    expect(standingOf(rows, '2026-12-10').phase).toBe('open');
  });
});
