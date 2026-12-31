import type { LearningParticipantProgress } from '../api';
import { dayAndMonth } from '../trainings/dayOpening';
import { brasiliaToday } from '@/access/dates';
import { hasStarted } from './participantProgress';

/** A step of the training and who is in it. Each person is in exactly one, so the steps add up to everyone who receives it. */
export interface Step {
  /** A word that says which step it is, for a list and for an address ("no-dia-2"). */
  key: string;
  kind: 'not-started' | 'day' | 'waiting' | 'completed';
  label: string;
  people: ReadonlySet<string>;
}

/** One day of the training and how the people who receive it are doing in it. */
export interface DayStanding {
  key: string;
  numbered: boolean;
  /** "Dia 3", or the name of a day that has no position. */
  name: string;
  /** What the day is about, when its name does not say it. */
  title: string | null;
  opensOn: string | null;
  /** Still to open. */
  closed: boolean;
  /** How many receive it: the three groups add up to them. */
  people: number;
  /** Who finished the day. */
  done: ReadonlySet<string>;
  /** Who started it and has not finished. */
  started: ReadonlySet<string>;
  notStarted: ReadonlySet<string>;
}

/**
 * How a training stands today. `before`: no day has opened yet; `running`: some are open and some still to come; `open`:
 * every day is open (the last one came, or the training opens all at once).
 */
type Phase = 'before' | 'running' | 'open';

export interface Standing {
  phase: Phase;
  steps: Step[];
  days: DayStanding[];
  people: number;
  /** Who watched something. */
  started: ReadonlySet<string>;
  /** Who finished every day. */
  completed: ReadonlySet<string>;
  /** Who finished every day already open: they owe nothing today. The three groups add up to everyone. */
  upToDate: ReadonlySet<string>;
  /** Who started and has a day already open to finish. */
  behind: ReadonlySet<string>;
  /** Who watched nothing, with a day already open. */
  notStarted: ReadonlySet<string>;
}

interface Track {
  /** The order it was found in the rows. */
  index: number;
  /** The key of its day: a day may hold more than one track (they share its position); a track with no position is a day of its own. */
  key: string;
  numbered: boolean;
  position: number;
  title: string;
  opensOn: string | null;
  closed: boolean;
  /** Its place among the tracks, by day and then by title; tracks that tie share it. */
  rank: number;
  /** Where its day is in the list of days. */
  day: number;
}

interface Day extends DayStanding {
  done: Set<string>; started: Set<string>; notStarted: Set<string>;
  titles: Set<string>;
  /** Who is at the day today, and who waits for it to open. */
  at: Set<string>; waiting: Set<string>;
}

interface Person { started: boolean; own: number[] }

const UNFINISHED = 1;
const TOUCHED = 2;
// one for every call: asking for the order of two names with the locale each time was what took a second with 5.000 people
const byTitle = new Intl.Collator('pt-BR', { numeric: true });

/** Which day a row is of: tracks with the same position in a training are one day, and one with no position is a day of its own. */
export const dayKeyOf = (row: Pick<LearningParticipantProgress, 'trackId' | 'sipatEventId' | 'dayPosition'>): string =>
  (row.dayPosition != null ? `${row.sipatEventId ?? ''}#${row.dayPosition}` : row.trackId);

/** What the rows say: each track once, and one number per row of each person. */
function readRows(rows: readonly LearningParticipantProgress[], today: string) {
  const tracks = new Map<string, Track>();
  const found: Track[] = [];
  const people = new Map<string, Person>();

  for (const row of rows) {
    let track = tracks.get(row.trackId);
    if (!track) {
      const numbered = row.dayPosition != null;
      const opensOn = row.opensOn ?? null;
      track = {
        index: found.length, key: dayKeyOf(row), numbered, position: row.dayPosition ?? 1e6, title: row.trackTitle, opensOn,
        closed: !!opensOn && opensOn > today, rank: 0, day: 0,
      };
      tracks.set(row.trackId, track);
      found.push(track);
    }
    let person = people.get(row.participantId);
    if (!person) { person = { started: false, own: [] }; people.set(row.participantId, person); }
    const touched = hasStarted(row);
    if (touched) person.started = true;
    person.own.push(track.index * 4 + (row.isCompleted ? 0 : UNFINISHED) + (touched ? TOUCHED : 0));
  }
  return { found, people };
}

/** The days of the training, in order; it also gives each track its rank and its day. */
function daysOf(found: readonly Track[]): Day[] {
  const days: Day[] = [];
  const dayByKey = new Map<string, number>();
  const ordered = [...found].sort((left, right) => left.position - right.position || byTitle.compare(left.title, right.title) || left.index - right.index);
  ordered.forEach((track, place) => {
    const previous = ordered[place - 1];
    track.rank = previous && previous.position === track.position && byTitle.compare(previous.title, track.title) === 0 ? previous.rank : place;
    let day = dayByKey.get(track.key);
    if (day === undefined) {
      day = days.length;
      dayByKey.set(track.key, day);
      // the first track of a day says its name and when it opens
      days.push({
        key: track.key, numbered: track.numbered, name: track.numbered ? `Dia ${track.position}` : track.title, title: null, opensOn: track.opensOn,
        closed: track.closed, people: 0, done: new Set(), started: new Set(), notStarted: new Set(), titles: new Set(), at: new Set(), waiting: new Set(),
      });
    }
    days[day].titles.add(track.title);
    track.day = day;
  });
  for (const day of days) {
    const [title] = day.titles;
    // "SIPAT 2026 - Dia 1" says nothing that "Dia 1" does not
    day.title = day.numbered && day.titles.size === 1 && !title.endsWith(day.name) ? title : null;
  }
  return days;
}

/** Puts each person where they are: in a group of the training and, when there is one, at a day. */
function placePeople(people: ReadonlyMap<string, Person>, found: readonly Track[], days: Day[]) {
  const notStarted = new Set<string>();
  const behind = new Set<string>();
  const upToDate = new Set<string>();
  const completed = new Set<string>();
  const started = new Set<string>();
  // what each day holds for the person being read: whose turn it was the last time the day was seen, and what was found
  const seenBy = new Int32Array(days.length).fill(-1);
  const state = new Uint8Array(days.length);
  const mine = new Int32Array(days.length);
  let turn = 0;
  for (const [id, person] of people) {
    // the first row left to do, and the first one already open, in the order of the days; among rows that tie, the one read first
    let left: Track | null = null;
    let open: Track | null = null;
    let count = 0;
    for (const cell of person.own) {
      const track = found[cell >> 2];
      const flags = cell & 3;
      if (seenBy[track.day] === turn) state[track.day] |= flags;
      else { seenBy[track.day] = turn; state[track.day] = flags; mine[count++] = track.day; }
      if (flags & UNFINISHED) {
        if (!left || track.rank < left.rank) left = track;
        if (!track.closed && (!open || track.rank < open.rank)) open = track;
      }
    }
    for (let index = 0; index < count; index++) {
      const day = days[mine[index]];
      const flags = state[mine[index]];
      day.people++;
      if (!(flags & UNFINISHED)) day.done.add(id);
      else if (flags & TOUCHED) day.started.add(id);
      else day.notStarted.add(id);
    }
    if (person.started) started.add(id);
    if (!left) { completed.add(id); upToDate.add(id); }
    else if (!open) { days[left.day].waiting.add(id); upToDate.add(id); }
    else if (!person.started) notStarted.add(id);
    else { days[open.day].at.add(id); behind.add(id); }
    turn++;
  }
  return { notStarted, behind, upToDate, completed, started };
}

/** Who is at each step: not started, at a day open, waiting for one still closed, or done. */
function stepsOf(days: readonly Day[], notStarted: ReadonlySet<string>, completed: ReadonlySet<string>): Step[] {
  const steps: Step[] = [{ key: 'nao-comecaram', kind: 'not-started', label: 'Não começaram', people: notStarted }];
  for (const [index, day] of days.entries()) {
    const name = day.title ? `${day.name} · ${day.title}` : day.name;
    // nobody is at a day still closed, and nobody waits for one already open
    if (!day.closed) steps.push({ key: `no-dia-${index + 1}`, kind: 'day', label: `Estão ${day.numbered ? 'no' : 'em'} ${name}`, people: day.at });
    else if (day.waiting.size > 0) {
      steps.push({
        key: `esperando-dia-${index + 1}`, kind: 'waiting', people: day.waiting,
        label: `Esperando ${day.numbered ? 'o ' : ''}${day.name} abrir, em ${dayAndMonth(day.opensOn!)}`,
      });
    }
  }
  steps.push({ key: 'concluiram', kind: 'completed', label: 'Concluíram', people: completed });
  return steps;
}

/**
 * Where each person is in one training, and how each of its days is going. A person is at the first day open to them that
 * they have not finished; who has finished every day already open waits for the next one, and is not behind.
 *
 * The rows are read once and never sorted: what a track says (its day, title and date) is the same in every one of its
 * rows, so it is worked out on the first, the few tracks are put in order, and each person keeps one number per row.
 */
export function standingOf(rows: readonly LearningParticipantProgress[], today: string = brasiliaToday()): Standing {
  const { found, people } = readRows(rows, today);
  const days = daysOf(found);
  const { notStarted, behind, upToDate, completed, started } = placePeople(people, found, days);
  const steps = stepsOf(days, notStarted, completed);

  const closed = days.filter(day => day.closed).length;
  return {
    phase: days.length > 0 && closed === days.length ? 'before' : closed > 0 ? 'running' : 'open',
    steps,
    days: days.map(day => ({
      key: day.key, numbered: day.numbered, name: day.name, title: day.title, opensOn: day.opensOn, closed: day.closed,
      people: day.people, done: day.done, started: day.started, notStarted: day.notStarted,
    })),
    people: people.size,
    started,
    completed,
    upToDate,
    behind,
    notStarted,
  };
}

/** The people of one training, by how far they are. */
export function trainingSplit(rows: readonly LearningParticipantProgress[]) {
  const people = new Map<string, { started: boolean; done: boolean }>();
  for (const row of rows) {
    const person = people.get(row.participantId) ?? { started: false, done: true };
    person.started ||= hasStarted(row);
    person.done &&= row.isCompleted;
    people.set(row.participantId, person);
  }
  const all = [...people.values()];
  const completed = all.filter(person => person.done).length;
  const inProgress = all.filter(person => !person.done && person.started).length;
  return { people: all.length, completed, inProgress, notStarted: all.length - completed - inProgress };
}
