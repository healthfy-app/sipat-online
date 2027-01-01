import { useEffect, useMemo, useState } from 'react';
import type { CompanyRegistry, LearningParticipantProgress, ParticipantAccount, ParticipantProfile } from '@/api';
import { useSort, sorted } from '@/components/ui/sort';
import { useDebounced } from '@/lib/useDebounced';
import { filterParticipantProgress, receiving, summarizeParticipants } from '@/dashboard/participantProgress';
import { filterByTraining, type useTrainingFilter } from '@/trainings/useTrainingFilter';
import { collaboratorValue, firstDirection, type CollaboratorColumn } from './collaboratorOrder';
import type { ListFilter } from './collaboratorsLists';
import { filterByPlacement } from './profileFilter';
import type { useCollaboratorFilters } from './useCollaboratorFilters';
import { useCollaboratorList } from './useCollaboratorList';

const byName = new Intl.Collator('pt-BR');

/**
 * Who of the company is on screen, after the training chosen and the filters: the page of the list with its selection,
 * the numbers on top and who goes in the report.
 */
export function useListedCollaborators({ people, rows, profiles, registry, training, filters: { search, setSearch, filter, setFilter, unitFilter, sectorFilter, levelFilter } }: {
  people: ParticipantAccount[] | null; rows: LearningParticipantProgress[]; profiles: Map<string, ParticipantProfile> | null; registry: CompanyRegistry | null;
  training: ReturnType<typeof useTrainingFilter>; filters: ReturnType<typeof useCollaboratorFilters>;
}) {
  // the ones that do not receive the training chosen, shown only when asked for
  const [showOutside, setShowOutside] = useState(false);
  const trainingRows = useMemo(() => filterByTraining(rows, training.selectedId), [training.selectedId, rows]);
  useEffect(() => { setShowOutside(false); }, [training.selectedId]);
  const placed = useMemo(
    () => (profiles ? new Set(filterByPlacement(people ?? [], profiles, unitFilter, sectorFilter).map(person => person.id)) : null),
    [people, profiles, unitFilter, sectorFilter],
  );
  // the people of the unit and the sector on screen
  const inScope = useMemo(
    () => (people ?? []).filter(person => (!placed || placed.has(person.id)) && (levelFilter === 'all' || (person.level ?? 'Collaborator') === levelFilter)),
    [people, placed, levelFilter],
  );
  const within = useMemo(() => receiving(inScope, trainingRows), [inScope, trainingRows]);
  // with a training chosen, who does not receive it stays out until asked for
  const listed = useMemo(() => {
    if (training.selectedId === null || showOutside || filter === 'no-tracks') return inScope;
    const outside = new Set(within.outside.map(person => person.id));
    return inScope.filter(person => !outside.has(person.id));
  }, [inScope, within, training.selectedId, showOutside, filter]);
  const summaries = useMemo(() => summarizeParticipants(listed, trainingRows), [listed, trainingRows]);
  // the list follows the search once the typing pauses, not at every key
  const typed = useDebounced(search);
  // it opens by who went furthest: the ones who finished first, then from the most to the least; by name inside a draw
  const order = useSort<CollaboratorColumn>('progress', 'descending', firstDirection);
  const visible = useMemo(
    () => sorted(
      filterParticipantProgress(summaries, typed, filter === 'active' ? 'all' : filter)
        .filter(item => filter !== 'active' || item.participant.isActive)
        .sort((a, b) => byName.compare(a.participant.displayName, b.participant.displayName)),
      collaboratorValue(order.key, profiles, registry), order.direction),
    [summaries, typed, filter, order.key, order.direction, profiles, registry],
  );
  const listKey = JSON.stringify([typed, filter, unitFilter, sectorFilter, levelFilter, training.selectedId, showOutside, order.key, order.direction]);
  const list = useCollaboratorList(visible, listKey);
  // the numbers on top follow the unit and the sector picked, so a unit or a sector is read at a glance; with a training
  // chosen they are only of who receives it
  const counts = useMemo(() => {
    const doing = summarizeParticipants(within.people, trainingRows);
    return {
      total: inScope.length,
      active: inScope.filter(person => person.isActive).length,
      receiving: within.people.length,
      completed: doing.filter(item => item.status === 'completed').length,
      running: doing.filter(item => item.status === 'in-progress').length,
    };
  }, [inScope, within, trainingRows]);
  // the spreadsheet is of the people on screen: who lost the access only goes when the list is showing them
  const reported = listed.filter(person => person.isActive || filter === 'all' || filter === 'inactive');

  // who has access is counted with a training chosen too, and there the list needs the ones out of it
  const withOutside = (which: ListFilter) => which === 'active' && training.selectedId !== null;
  /** The number on top whose people are the ones in the list now, whatever the unit, the sector and the level. */
  const showing = search.trim() === '' && showOutside === withOutside(filter) ? filter : null;
  /** Puts the people of a number on top in the list; the same number again puts it back as it opens. */
  const show = (which: ListFilter) => {
    setSearch('');
    setFilter(which === showing ? 'active' : which);
    setShowOutside(which !== showing && withOutside(which));
  };

  return {
    trainingRows, showOutside, setShowOutside, outside: training.selectedId !== null ? within.outside.length : 0,
    total: summaries.length, visible: visible.length, list, order, counts, reported, showing, show,
  };
}
