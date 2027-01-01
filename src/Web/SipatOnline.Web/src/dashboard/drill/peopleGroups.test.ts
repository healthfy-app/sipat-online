import { describe, expect, it } from 'vitest';
import type { LearningParticipantProgress } from '@/api';
import { toParticipantRows } from '@/dashboard/companyDashboardData';
import { paceOf } from '@/dashboard/pace';
import { summarizeParticipants } from '@/dashboard/participantProgress';
import { standingOf } from '@/dashboard/whereAreThey';
import { dateKey, dayKey, peopleGroups, situationKey, unitKey } from './peopleGroups';

const people = ['ana', 'bruno', 'carla'].map(id => ({ id, displayName: id, loginIdentifier: id, isActive: true }));
const day = (participantId: string, dayPosition: number, done: number, completedAt?: string): LearningParticipantProgress => ({
  participantId, displayName: participantId, loginIdentifier: participantId, trackId: `t${dayPosition}`, trackTitle: dayPosition === 1 ? 'Ergonomia' : 'SIPAT - Dia 2',
  assignedAt: '2026-12-01T00:00:00Z', sipatEventId: 's1', dayPosition, lessonCount: 4, completedLessonCount: done, progressPercentage: done * 25,
  isCompleted: done === 4, completedAt, watchedMilliseconds: done * 60_000,
});
const participation = [day('ana', 1, 4, '2026-12-08T15:00:00Z'), day('ana', 2, 4, '2026-12-09T15:00:00Z'), day('bruno', 1, 1), day('bruno', 2, 0), day('carla', 1, 0), day('carla', 2, 0)];
const rows = toParticipantRows(summarizeParticipants(people, participation));
const groups = (several = false) => peopleGroups({
  rows, outside: [], participation, standing: several ? null : standingOf(participation), pace: paceOf(participation),
  unitRows: [{ unitId: 'u1', name: 'Matriz', people: new Set(['ana', 'bruno']), groups: { ok: new Set(['ana']), behind: new Set(['bruno']), 'not-started': new Set() }, okPercent: 50 }],
});
const whoIn = (all: ReturnType<typeof groups>, key: string) => [...all.get(key)?.people ?? []];

describe('who each number of the overview counts', () => {
  it('tells apart how each one is in the training, and in several of them', () => {
    expect([situationKey('ok'), situationKey('behind'), situationKey('not-started'), 'participaram', 'concluiram'].map(key => whoIn(groups(), key)))
      .toEqual([['ana'], ['bruno'], ['carla'], ['ana', 'bruno'], ['ana']]);
    expect([situationKey('ok'), situationKey('behind'), 'participaram'].map(key => whoIn(groups(true), key))).toEqual([['ana'], ['bruno'], ['ana', 'bruno']]);
  });

  it('says of each day what it knows of whoever is in it', () => {
    const done = groups().get(dayKey(0, 'concluiram'))!;
    expect([done.title, done.of, [...done.told!.read().values()].map(told => told.text)]).toEqual(['Concluíram o Dia 1', 'Ergonomia', ['08/12, 12:00']]);
    const started = groups().get(dayKey(0, 'comecaram'))!;
    expect([[...started.people], started.told!.read().get('bruno')!.text]).toEqual([['bruno'], '1 de 4']);
    // the second day is called by its number alone, which its name repeats
    expect(groups().get(dayKey(1, 'nao-comecaram'))).toMatchObject({ title: 'Não começaram o Dia 2', of: null, people: new Set(['bruno', 'carla']) });
  });

  it('has the ones of each date and of each unit', () => {
    const on = groups().get(dateKey('2026-12-09', 'concluiram'))!;
    expect([on.title, [...on.people], on.told!.read().get('ana')!.text]).toEqual(['Concluíram um dia em 09/12', ['ana'], 'Dia 2']);
    expect(groups().get(unitKey('u1', 'behind'))).toMatchObject({ title: 'Pendentes', of: 'Matriz', people: new Set(['bruno']) });
  });
});
