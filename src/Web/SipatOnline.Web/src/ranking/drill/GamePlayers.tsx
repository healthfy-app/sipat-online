import { useCallback, useMemo } from 'react';
import { listGamePlayers, type GamePlayer, type PartAsked, type RankingCut } from '@/api';
import { sectorColumn, unitColumn, whoColumn } from '@/collaborators/person/personColumns';
import { countColumn, whenColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';

/** Who played a game, whoever made the most of it first. */
export function GamePlayers({ gameId, cut: { place, sectorId }, label, onOpen }: { gameId: string; cut: RankingCut; label: string; onOpen: (player: GamePlayer) => void }) {
  const read = useCallback((part: PartAsked) => listGamePlayers(gameId, { place, sectorId }, part), [gameId, place, sectorId]);
  const columns = useMemo((): RecordColumn<GamePlayer, 'name' | 'unit' | 'sector' | 'stars' | 'points' | 'playedAt'>[] => [
    whoColumn(), ...(place ? [] : [unitColumn]), ...(sectorId ? [] : [sectorColumn]),
    countColumn('stars', 'Estrelas', player => player.stars), countColumn('points', 'Pontos', player => player.points),
    whenColumn('playedAt', 'Quando', player => player.playedAt, 'max-sm:hidden'),
  ], [place, sectorId]);
  return <ServerRecordList columns={columns} empty="Ninguém jogou este jogo ainda." find="Buscar por nome ou login" label={label}
    onOpen={onOpen} opens={player => player.person !== null} read={read} start="points" />;
}
