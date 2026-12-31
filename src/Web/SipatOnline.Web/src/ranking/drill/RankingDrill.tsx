import { NO_UNIT, type CompanyRanking, type GameMetric, type RankingCut, type RankingHeadcount } from '@/api';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { periodName } from '../companyRankingText';
import { CountedPeople, type CountedColumn } from './CountedPeople';
import { GamePlayers } from './GamePlayers';
import { gameKind, rankingKind, type RankingNumber } from './rankingSteps';

/** Each number of the page: what it is called, whom it counts and the column that explains it. */
const numbers: Record<RankingNumber, { title: string; who?: RankingHeadcount; start: CountedColumn }> = {
  pessoas: { title: 'Pessoas', start: 'name' },
  jogaram: { title: 'Já jogaram', who: 'players', start: 'points' },
  jogos: { title: 'Jogos concluídos', who: 'players', start: 'games' },
  pontos: { title: 'Pontos por pessoa', start: 'points' },
  estrelas: { title: 'Estrelas', who: 'players', start: 'stars' },
  'sem-pontos': { title: 'Ainda sem pontos', who: 'pointless', start: 'name' },
};
const isNumber = (word: string): word is RankingNumber => Object.hasOwn(numbers, word);

/** What is behind the numbers of the ranking: who is in each, who played each game and, of each person, the training to the last video. */
export function RankingDrill({ drill, data, games, cut }: { drill: Drill; data: CompanyRanking; games: readonly GameMetric[] | null; cut: RankingCut }) {
  const toPerson = (person: { id: string }) => drill.open(personStep(person.id));

  const ofNumber = (about: string): DrillView | null => {
    const [number, unitId, sectorId = null] = about.split('_');
    if (!isNumber(number)) return null;
    const { title, who, start } = numbers[number];
    const people = (label: string, of: RankingCut) => <CountedPeople cut={of} label={label} onOpen={toPerson} start={start} who={who} />;
    if (!unitId) return { title, description: periodName(cut.period), body: people(title, cut) };
    const group = [...data.units, ...data.sectors].find(item => (item.unitId ?? NO_UNIT) === unitId && item.sectorId === sectorId);
    if (!group) return null;
    const name = [group.name, group.within].filter(Boolean).join(' · ');
    return { title: name, named: true, description: title, body: people(name, { ...cut, place: unitId, sectorId }) };
  };

  const ofGame = (id: string): DrillView => {
    const title = games?.find(game => game.id === id)?.title;
    return { title: title ?? 'Jogo', named: !!title, description: 'Quem jogou, desde o início', body: <GamePlayers cut={cut} gameId={id} label="Quem jogou" onOpen={toPerson} /> };
  };

  return <DrillPanel drill={drill} views={{ [rankingKind]: ofNumber, [gameKind]: ofGame, [personKind]: about => personView(about) }} />;
}
