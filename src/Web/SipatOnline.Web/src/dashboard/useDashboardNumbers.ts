import { useMemo } from 'react';
import type { CompanyCertificate, LearningParticipantProgress } from '../api';
import { receiving, summarizeCompanyProgress, summarizeParticipants, type CompanyLearningOverview } from './participantProgress';
import { inPlace, type UnitScope } from '@/trainings/audience/unitScope';
import { filterByTraining, type useTrainingFilter } from '../trainings/useTrainingFilter';
import { totalWatchedMilliseconds } from './activity';
import { byUnit, type UnitGroup } from './units/byUnit';
import { toParticipantRows, type ParticipantRow } from './companyDashboardData';
import { peopleGroups } from './drill/peopleGroups';
import { paceOf } from './pace';
import type { useCompanyOverview } from './useCompanyOverview';
import { standingOf, type Standing } from './whereAreThey';

export interface DashboardData {
  overview: CompanyLearningOverview;
  rows: ParticipantRow[];
  participation: LearningParticipantProgress[];
  /** Who has access and does not receive the training: they are in no other number of the page. */
  outside: ParticipantRow[];
}

/** Every number of the overview, worked out of what was read, for the training and the unit on screen. */
export function useDashboardNumbers(
  { loaded, profiles, registry, certificates }: ReturnType<typeof useCompanyOverview>,
  training: ReturnType<typeof useTrainingFilter>, unitScope: UnitScope,
) {
  const { place } = unitScope;
  // every number of the page (cards, charts, table, spreadsheet) is about the training chosen and only who receives it, so
  // one person's finished SIPAT does not hide a fire drill not started, and who does not receive it weighs on nothing
  const data = useMemo<DashboardData | null>(() => {
    if (!loaded) return null;
    const here = inPlace(profiles ?? new Map(), profiles ? place : null);
    const { people, rows: participation, outside } = receiving(loaded.participants.filter(person => here(person.id)), filterByTraining(loaded.participation, training.selectedId));
    // once for the cards and the table: with thousands of people it is the heaviest count of the page
    const summaries = summarizeParticipants(people, participation);
    return {
      overview: summarizeCompanyProgress(people, participation, summaries),
      rows: toParticipantRows(summaries),
      participation,
      outside: toParticipantRows(summarizeParticipants(outside, [])),
    };
  }, [loaded, training.selectedId, profiles, place]);
  const certificatesByPerson = useMemo(() => {
    if (!certificates) return undefined;
    const byPerson = new Map<string, CompanyCertificate[]>();
    for (const certificate of filterByTraining(certificates, training.selectedId)) {
      byPerson.set(certificate.participantId, [...(byPerson.get(certificate.participantId) ?? []), certificate]);
    }
    for (const list of byPerson.values()) list.sort((a, b) => b.issuedAt.localeCompare(a.issuedAt));
    return byPerson;
  }, [certificates, training.selectedId]);
  // with several trainings on screen there are no days to tell: each training has its own
  const byTraining = training.selectedId === null && training.trainings.length > 1;
  // where each person is, who is up to date and how each day goes: one read of the rows for all of it
  const standing: Standing | null = useMemo(() => (data && !byTraining && data.participation.length > 0 ? standingOf(data.participation) : null), [data, byTraining]);
  const watched = useMemo(() => (data ? totalWatchedMilliseconds(data.participation) : 0), [data]);
  const pace = useMemo(() => paceOf(data?.participation ?? []), [data]);
  // how each unit that receives it is doing, while the whole company is on screen; a unit put away is still where its people are
  const unitRows = useMemo(() => {
    if (!data || !profiles || !unitScope.active || place !== null) return [];
    const groupOf = standing
      ? (row: ParticipantRow): UnitGroup => (standing.upToDate.has(row.id) ? 'ok' : standing.notStarted.has(row.id) ? 'not-started' : 'behind')
      : (row: ParticipantRow): UnitGroup => (row.status === 'completed' ? 'ok' : row.status === 'in-progress' ? 'behind' : 'not-started');
    return byUnit(data.rows, profiles, registry?.units ?? unitScope.units, groupOf);
  }, [data, profiles, unitScope.active, place, unitScope.units, registry, standing]);
  const groups = useMemo(() => peopleGroups({
    rows: data?.rows ?? [], outside: data?.outside ?? [], participation: data?.participation ?? [], standing, unitRows, pace,
  }), [data, standing, unitRows, pace]);
  return { data, certificatesByPerson, byTraining, standing, watched, pace, unitRows, groups };
}
