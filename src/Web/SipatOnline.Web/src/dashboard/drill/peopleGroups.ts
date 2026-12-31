import type { LearningParticipantProgress } from '@/api';
import type { SortValue } from '@/components/ui/sort';
import { dateLabel } from '@/dashboard/columnPoints';
import { completionDate, formatDuration, type ParticipantRow } from '@/dashboard/companyDashboardData';
import type { ParticipantProgressStatus } from '@/dashboard/participantProgress';
import type { UnitGroup, UnitRow } from '@/dashboard/units/byUnit';
import { groupLabels, groupOrder } from '@/dashboard/units/unitGroups';
import type { Pace } from '@/dashboard/pace';
import { dayKeyOf, type Standing } from '@/dashboard/whereAreThey';
import { brasiliaShortMoment } from '@/lib/format';

/** What a number knows of each person it counts, besides how they are in the training. It is only read when the list opens. */
interface Told { label: string; read: () => ReadonlyMap<string, { by: SortValue; text: string }> }

/** Who a number of the overview counts: the number is how many they are, and what it opens is the list of them. */
export interface PeopleGroup {
  title: string;
  /** The unit, or the day, they are of, by the name it was given. */
  of?: string | null;
  /** They are all of one unit, which `of` says. */
  inOneUnit?: boolean;
  /** What is true of all of them. */
  note?: string;
  people: ReadonlySet<string>;
  told?: Told;
}
/** Every number of people of the overview, by the word its list has in the address. */
export type PeopleGroups = ReadonlyMap<string, PeopleGroup>;
type Named = [key: string, group: PeopleGroup];

const words: Record<UnitGroup, string> = { ok: 'em-dia', behind: 'pendentes', 'not-started': 'nao-comecaram' };
export const situationKey = (group: UnitGroup) => words[group];
export const unitKey = (unitId: string | null, group?: UnitGroup) => `${group ? words[group] : 'recebem'}-na-unidade-${unitId ?? 'nenhuma'}`;
export const dayKey = (index: number, how: 'concluiram' | 'comecaram' | 'nao-comecaram') => `${how}-o-dia-${index + 1}`;
export const dateKey = (date: string, what: 'concluiram' | 'assistiram') => `${what}-em-${date}`;

const notes: Record<UnitGroup, string> = {
  ok: 'Fizeram todos os dias já abertos', behind: 'Começaram e têm dia aberto para terminar', 'not-started': 'Ainda não assistiram nenhum vídeo',
};
const idsOf = (rows: readonly { id: string }[]): ReadonlySet<string> => new Set(rows.map(row => row.id));

interface Overview {
  rows: readonly ParticipantRow[];
  /** Who has access and does not receive the training. */
  outside: readonly ParticipantRow[];
  participation: readonly LearningParticipantProgress[];
  /** How the training on screen stands; nothing when there are several. */
  standing: Standing | null;
  unitRows: readonly UnitRow[];
  pace: Pace;
}

/** How each one is today: in the training on screen, or in all of them together when there are several. */
function bySituation({ rows, outside, standing }: Overview): Named[] {
  const having = (...statuses: ParticipantProgressStatus[]) => idsOf(rows.filter(row => statuses.includes(row.status)));
  const labels = groupLabels(standing);
  const watched = rows.filter(row => row.watchedMilliseconds > 0);
  return [
    ['recebem', { title: standing ? 'Recebem o treinamento' : 'Recebem algum treinamento', people: idsOf(rows) }],
    ['nao-recebem', { title: 'Não recebem', note: 'Têm acesso e não recebem o treinamento', people: idsOf(outside) }],
    ['participaram', { title: 'Participaram', people: standing?.started ?? having('completed', 'in-progress') }],
    [words.ok, { title: labels.ok, note: standing?.phase === 'running' ? notes.ok : undefined, people: standing?.upToDate ?? having('completed') }],
    [words.behind, { title: labels.behind, note: standing ? notes.behind : undefined, people: standing?.behind ?? having('in-progress') }],
    [words['not-started'], { title: labels['not-started'], note: notes['not-started'], people: standing?.notStarted ?? having('not-started') }],
    ['concluiram', { title: standing ? 'Concluíram' : 'Concluíram tudo', people: standing?.completed ?? having('completed') }],
    ['tempo-assistido', { title: 'Tempo assistido', people: idsOf(watched), told: {
      label: 'Tempo assistido', read: () => new Map(watched.map(row => [row.id, { by: row.watchedMilliseconds, text: formatDuration(row.watchedMilliseconds) }])),
    } }],
  ];
}

/** Where each one is, and what became of each day of the training on screen. */
function byDay({ standing, participation }: Overview): Named[] {
  if (!standing) return [];
  const steps = standing.steps.filter(step => step.kind === 'day' || step.kind === 'waiting').map((step): Named => [step.key, { title: step.label, people: step.people }]);
  return [...steps, ...standing.days.flatMap((day, index): Named[] => {
    // a day with no number goes by the name it was given, which is said apart
    const of = day.numbered ? day.title : day.name;
    // a day can have more than one course: it is finished with the last of them, and its videos are the ones of all
    const read = () => {
      const work = new Map<string, { finished: number; done: number; videos: number }>();
      for (const row of participation) {
        if (dayKeyOf(row) !== day.key) continue;
        const mine = work.get(row.participantId) ?? { finished: 0, done: 0, videos: 0 };
        work.set(row.participantId, {
          finished: Math.max(mine.finished, row.completedAt ? Date.parse(row.completedAt) : 0),
          done: mine.done + row.completedLessonCount, videos: mine.videos + row.lessonCount,
        });
      }
      return work;
    };
    return [
      [dayKey(index, 'concluiram'), { title: day.numbered ? `Concluíram o ${day.name}` : 'Concluíram', of, people: day.done, told: {
        label: 'Concluído em', read: () => new Map([...read()].filter(([, { finished }]) => finished > 0)
          .map(([id, { finished }]) => [id, { by: finished, text: brasiliaShortMoment(new Date(finished)) }])),
      } }],
      [dayKey(index, 'comecaram'), { title: day.numbered ? `Começaram o ${day.name}` : 'Começaram', of, note: 'Ainda não terminaram o dia', people: day.started, told: {
        label: 'Vídeos do dia', read: () => new Map([...read()].map(([id, { done, videos }]) => [id, { by: done / videos, text: `${done} de ${videos}` }])),
      } }],
      [dayKey(index, 'nao-comecaram'), { title: day.numbered ? `Não começaram o ${day.name}` : 'Não começaram', of, people: day.notStarted }],
    ];
  })];
}

/** Who finished a day, and who came in, on each date. */
function byDate({ pace: { completions, visits, finished, lately }, participation, standing }: Overview): Named[] {
  const nameOf = new Map(standing?.days.map(day => [day.key, day.name]));
  /** The days of training each one finished on a date. */
  const finishedOn = (date: string): Told => ({ label: 'O que concluiu', read: () => {
    const names = new Map<string, Set<string>>();
    for (const row of participation) {
      if (completionDate(row) === date) names.set(row.participantId, (names.get(row.participantId) ?? new Set()).add(nameOf.get(dayKeyOf(row)) ?? row.trackTitle));
    }
    return new Map([...names].map(([id, days]) => [id, { by: [...days].join(', '), text: [...days].join(', ') }]));
  } });
  const shortly = (date: string) => dateLabel(date, { day: '2-digit', month: '2-digit' });
  return [
    ['concluiram-algum-dia', { title: 'Concluíram algum dia', people: finished }],
    ['assistiram-em-7-dias', { title: 'Assistiram nos últimos 7 dias', people: lately }],
    ...completions.map(({ date, people }): Named => [dateKey(date, 'concluiram'), { title: `Concluíram um dia em ${shortly(date)}`, people, told: finishedOn(date) }]),
    ...visits.map(({ date, people }): Named => [dateKey(date, 'assistiram'), { title: `Assistiram em ${shortly(date)}`, people }]),
  ];
}

/** How the people of each unit are. */
function byUnit({ unitRows, standing }: Overview): Named[] {
  const labels = groupLabels(standing);
  return unitRows.flatMap((unit): Named[] => [
    [unitKey(unit.unitId), { title: standing ? 'Recebem o treinamento' : 'Recebem algum treinamento', of: unit.name, inOneUnit: true, people: unit.people }],
    ...groupOrder.map((group): Named => [unitKey(unit.unitId, group), { title: labels[group], of: unit.name, inOneUnit: true, people: unit.groups[group] }]),
  ]);
}

/** Who each number of the overview counts. The screen writes how many they are and opens the list of them: the two are one thing. */
export const peopleGroups = (overview: Overview): PeopleGroups =>
  new Map([...bySituation(overview), ...byDay(overview), ...byDate(overview), ...byUnit(overview)]);
