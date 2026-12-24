import type { ParticipantRanking, RankingBy, RankingGroup, RankingPeriod, RankingPerson, RankingScope } from '@/api';
import { usePlan } from '@/plans/PlanContext';
import RankingPage from './RankingPage';
import { PageContent } from '@/components/ui/page';

const names: [string, string, string][] = [
  ['Ana Lima', 'Expedição', 'Fábrica'], ['Beto Nascimento', 'Manutenção', 'Fábrica'], ['Carla Dias', 'Financeiro', 'Escritório'], ['Diego Rocha', 'Expedição', 'Fábrica'],
  ['Elisa Prado', 'RH', 'Escritório'], ['Fábio Mota', 'Manutenção', 'Fábrica'], ['Gabi Torres', 'Qualidade', 'Fábrica'], ['Hugo Reis', 'Compras', 'Escritório'],
];
const people = (period: RankingPeriod): RankingPerson[] => names.map(([name, sector, unit], index) => ({
  position: index + 1, name, sector, unit, points: Math.round((8395 - index * 610 - (index % 2) * 85) / (period === 'today' ? 4 : 1)), stars: Math.max(2, 15 - index * 2), isMe: false,
}));
const sectors: RankingGroup[] = [
  { position: 1, name: 'Expedição', within: 'Fábrica', members: 24, players: 22, average: 5120 }, { position: 2, name: 'RH', within: 'Escritório', members: 6, players: 5, average: 4880 },
  { position: 3, name: 'Manutenção', within: 'Fábrica', members: 18, players: 13, average: 4310 }, { position: 4, name: 'Qualidade', within: 'Fábrica', members: 12, players: 7, average: 3640 },
  { position: 5, name: 'Financeiro', within: 'Escritório', members: 9, players: 4, average: 2890 },
];
const units: RankingGroup[] = [
  { position: 1, name: 'Fábrica', within: null, members: 54, players: 42, average: 4420 }, { position: 2, name: 'Escritório', within: null, members: 21, players: 14, average: 3910 },
];

/** A ranking of made-up people, to go through every way of looking at it. */
function sample(by: RankingBy, scope: RankingScope, period: RankingPeriod): ParticipantRanking {
  const head = { visible: true as const, showGroups: true, prize: 'Um dia de folga para o primeiro lugar e um café da manhã para o setor campeão.', by, scope, period, myUnit: null, mySector: null, canScopeUnit: false, canScopeSector: false, hasUnits: true, hasSectors: true };
  if (by === 'people') return { head, ranked: names.length, participants: 75, me: null, people: people(period) };
  const groups = by === 'unit' ? units : sectors;
  return { head, ranked: groups.length, best: groups[0].average, myGroup: null, groups };
}

/** The ranking as the company would see it, with made-up people: the tabs and the periods are there to be tried. */
export default function RankingTaste() {
  const { companyName } = usePlan();
  return <PageContent><div className="overflow-hidden rounded-3xl" data-sample><RankingPage embedded sample={sample} tenantName={companyName || 'Sua empresa'} /></div></PageContent>;
}
