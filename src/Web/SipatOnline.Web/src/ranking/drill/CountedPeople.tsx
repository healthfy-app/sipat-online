import { useCallback, useMemo } from 'react';
import { listRankingPeople, type CountedPerson, type PartAsked, type RankingCut, type RankingHeadcount } from '@/api';
import { sectorColumn, unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { countColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';

export type CountedColumn = 'name' | 'unit' | 'sector' | 'games' | 'stars' | 'points';

/** Who a number of the ranking counts and what each one made. What the number says of all of them is not said again of each one. */
export function CountedPeople({ cut: { place, sectorId, period }, who, label, start, onOpen }: {
  cut: RankingCut; who?: RankingHeadcount; label: string; start: CountedColumn; onOpen: (person: CountedPerson) => void;
}) {
  const read = useCallback((part: PartAsked) => listRankingPeople({ place, sectorId, period }, who, part), [place, sectorId, period, who]);
  const columns = useMemo((): RecordColumn<CountedPerson, CountedColumn>[] => [
    whoColumn(), ...(place ? [] : [unitColumn]), ...(sectorId ? [] : [sectorColumn]),
    countColumn('games', 'Jogos', person => person.games), countColumn('stars', 'Estrelas', person => person.stars),
    ...(who === 'pointless' ? [] : [countColumn<CountedPerson, 'points'>('points', 'Pontos', person => person.points)]),
  ], [place, sectorId, who]);
  return <ServerRecordList columns={columns} empty="Ninguém por aqui neste período." find="Buscar por nome" label={label} onOpen={onOpen} read={read} start={start} />;
}
