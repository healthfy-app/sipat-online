import { useCallback, useMemo } from 'react';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import type { ParticipantRow } from '@/dashboard/companyDashboardData';
import { DrillPanel, type DrillViews } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { plural } from '@/lib/format';
import type { PeopleGroup, PeopleGroups } from './peopleGroups';
import PeopleRecords from './PeopleRecords';

/** How many a list has, whose they are and what is true of all of them. */
function About({ people, of, note }: PeopleGroup) {
  return <>
    {plural(people.size, 'pessoa', 'pessoas')}
    {of && <> · <span data-no-translate>{of}</span></>}
    {note && <> · <span>{note}</span></>}
  </>;
}

/** What is behind the numbers of the overview: who each one counts and, of each of them, the training to the last video. */
export default function OverviewDrill({ drill, groups, rows, outside, placement, trainingId }: {
  drill: Drill; groups: PeopleGroups; rows: readonly ParticipantRow[]; outside: readonly ParticipantRow[];
  /** The unit of each person by name; absent when there is none, or when one is already chosen. */
  placement: ReadonlyMap<string, { unit: string }> | undefined; trainingId: string | null;
}) {
  const everyone = useMemo(() => [...rows, ...outside], [rows, outside]);
  const unitOf = useCallback((id: string) => placement?.get(id)?.unit, [placement]);
  const lists = Object.fromEntries([...groups].map(([key, group]) => [key, () => ({
    title: group.title, description: <About {...group} />,
    body: <PeopleRecords group={group} onOpen={id => drill.open(personStep(id))} rows={everyone} unitOf={placement && unitOf} />,
  })]));
  const views: DrillViews = { ...lists, [personKind]: id => personView(id, { known: everyone.find(row => row.id === id), trainingId }) };
  return <DrillPanel drill={drill} views={views} />;
}
