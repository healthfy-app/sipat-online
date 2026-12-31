import { useCallback } from 'react';
import { listLibraryGamePlayers, listTrainingsWithGame, type GameModule, type LibraryGamePlayer, type PartAsked } from '@/api';
import { whoColumn } from '@/collaborators/person/personColumns';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import { countColumn, whenColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import type { Drill } from '@/drill/useDrill';
import { UsingTrainings } from '@/trainings/UsingTrainings';
import { playedKind, usedKind } from './gameSteps';

const columns: readonly RecordColumn<LibraryGamePlayer, 'name' | 'stars' | 'points' | 'playedAt'>[] = [
  whoColumn(true), countColumn('stars', 'Estrelas', player => player.stars), countColumn('points', 'Pontos', player => player.points),
  whenColumn('playedAt', 'Quando', player => player.playedAt, 'max-sm:hidden'),
];

function Players({ gameId, onOpen }: { gameId: string; onOpen: (player: LibraryGamePlayer) => void }) {
  const read = useCallback((part: PartAsked) => listLibraryGamePlayers(gameId, part), [gameId]);
  return <ServerRecordList columns={columns} empty="Ninguém jogou este jogo ainda." find="Buscar por nome ou login" label="Quem jogou" onOpen={onOpen} opens={player => player.person !== null} read={read} start="points" />;
}

function Trainings({ gameId }: { gameId: string }) {
  return <UsingTrainings empty="Nenhum treinamento tem este jogo." label="Treinamentos com o jogo" read={useCallback((part: PartAsked) => listTrainingsWithGame(gameId, part), [gameId])} />;
}

/** What is behind the numbers of the games of the library: where each one is used and who played it, of every company, to the last video of each person. */
export default function GamesDrill({ drill, games }: { drill: Drill; games: readonly GameModule[] }) {
  const ofGame = (view: Omit<DrillView, 'title'>, id: string): DrillView | null => {
    const game = games.find(item => item.id === id);
    return game ? { ...view, title: game.title, named: true } : null;
  };
  return <DrillPanel drill={drill} views={{
    [usedKind]: id => ofGame({ description: 'Treinamentos em que este jogo está', body: <Trainings gameId={id} /> }, id),
    [playedKind]: id => ofGame({ description: 'Quem jogou, em todas as empresas', body: <Players gameId={id} onOpen={player => drill.open(personStep(player.id, player.companyId))} /> }, id),
    [personKind]: about => personView(about),
  }} />;
}
