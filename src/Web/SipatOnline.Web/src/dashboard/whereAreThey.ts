import type { LearningParticipantProgress } from '../api';
import { dayAndMonth, todayInBrasilia } from '../trainings/dayOpening';

/** A step of the training and who is in it. Each person is in exactly one, so the steps add up to everyone who receives it. */
export interface Step {
  key: string;
  kind: 'not-started' | 'day' | 'waiting' | 'completed';
  label: string;
  people: ReadonlySet<string>;
}

interface Day { key: string; numbered: boolean; name: string; title: string | null; opensOn: string | null }

/** A day may hold more than one track (they share its position); a track with no position is a day of its own. */
const dayKey = (row: LearningParticipantProgress) => (row.dayPosition == null ? row.trackId : `${row.sipatEventId ?? ''}#${row.dayPosition}`);

const inOrder = (rows: readonly LearningParticipantProgress[]) => [...rows].sort((left, right) =>
  (left.dayPosition ?? 1e6) - (right.dayPosition ?? 1e6) || left.trackTitle.localeCompare(right.trackTitle, 'pt-BR', { numeric: true }));

function daysOf(rows: readonly LearningParticipantProgress[]): Day[] {
  const days = new Map<string, { day: Day; titles: Set<string> }>();
  for (const row of inOrder(rows)) {
    const key = dayKey(row);
    const found = days.get(key);
    if (found) { found.titles.add(row.trackTitle); continue; }
    const numbered = row.dayPosition != null;
    days.set(key, {
      day: { key, numbered, name: numbered ? `Dia ${row.dayPosition}` : row.trackTitle, title: null, opensOn: row.opensOn ?? null },
      titles: new Set([row.trackTitle]),
    });
  }
  return [...days.values()].map(({ day, titles }) => {
    const [title] = titles;
    // "SIPAT 2026 - Dia 1" says nothing that "Dia 1" does not
    return { ...day, title: day.numbered && titles.size === 1 && !title.endsWith(day.name) ? title : null };
  });
}

/**
 * Where each person is in one training: the first day open to them that they have not finished. Who has finished every
 * day already open waits for the next one, and is not behind.
 */
export function whereAreThey(rows: readonly LearningParticipantProgress[], today: string = todayInBrasilia()): Step[] {
  const days = daysOf(rows);
  const notStarted = new Set<string>();
  const completed = new Set<string>();
  const at = new Map(days.map(day => [day.key, new Set<string>()]));
  const waiting = new Map(days.map(day => [day.key, new Set<string>()]));
  const isClosed = ({ opensOn }: { opensOn?: string | null }) => !!opensOn && opensOn > today;

  const byPerson = new Map<string, LearningParticipantProgress[]>();
  for (const row of inOrder(rows)) {
    const own = byPerson.get(row.participantId);
    if (own) own.push(row); else byPerson.set(row.participantId, [row]);
  }
  for (const [person, own] of byPerson) {
    const unfinished = own.filter(row => !row.isCompleted);
    const next = unfinished.find(row => !isClosed(row));
    if (unfinished.length === 0) completed.add(person);
    else if (!next) waiting.get(dayKey(unfinished[0]))!.add(person);
    else if (!own.some(row => row.completedLessonCount > 0 || row.progressPercentage > 0)) notStarted.add(person);
    else at.get(dayKey(next))!.add(person);
  }

  return [
    { key: 'not-started', kind: 'not-started', label: 'Não começaram', people: notStarted },
    ...days.flatMap((day): Step[] => {
      const name = day.title ? `${day.name} · ${day.title}` : day.name;
      // nobody is at a day still closed, and nobody waits for one already open
      if (!isClosed(day)) return [{ key: `at:${day.key}`, kind: 'day', label: `Estão ${day.numbered ? 'no' : 'em'} ${name}`, people: at.get(day.key)! }];
      const people = waiting.get(day.key)!;
      return people.size === 0 ? [] : [{
        key: `waiting:${day.key}`, kind: 'waiting', people,
        label: `Esperando ${day.numbered ? 'o ' : ''}${day.name} abrir, em ${dayAndMonth(day.opensOn!)}`,
      }];
    }),
    { key: 'completed', kind: 'completed', label: 'Concluíram', people: completed },
  ];
}

/** The people of one training, by how far they are. */
export function trainingSplit(rows: readonly LearningParticipantProgress[]) {
  const people = new Map<string, { started: boolean; done: boolean }>();
  for (const row of rows) {
    const person = people.get(row.participantId) ?? { started: false, done: true };
    person.started ||= row.completedLessonCount > 0 || row.progressPercentage > 0;
    person.done &&= row.isCompleted;
    people.set(row.participantId, person);
  }
  const all = [...people.values()];
  const completed = all.filter(person => person.done).length;
  const inProgress = all.filter(person => !person.done && person.started).length;
  return { people: all.length, completed, inProgress, notStarted: all.length - completed - inProgress };
}
