import { Gamepad2, Star, Trophy, Users } from 'lucide-react';
import type { CompanyRanking } from '@/api';
import { plural, whole } from '@/lib/format';
import { percent } from './companyRankingText';
import type { RankingNumber } from './drill/rankingSteps';
import Summary from './RankingSummary';

/** The numbers of the company's ranking; each opens who is in it. */
export function CompanyRankingNumbers({ data, onOpen }: { data: CompanyRanking; onOpen: (number: RankingNumber) => void }) {
  const opens = (number: RankingNumber, people: number) => (people > 0 ? () => onOpen(number) : undefined);
  return (
    <section aria-label="Números do ranking" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,13.5rem),1fr))] gap-4">
      <Summary icon={Users} label="Já jogaram" note={`${whole(data.players)} de ${plural(data.participants, 'colaborador', 'colaboradores')}`}
        onOpen={opens('jogaram', data.players)} suffix="%" value={percent(data.players, data.participants)} />
      <Summary icon={Gamepad2} label="Jogos concluídos" note="Nos jogos que valem para o ranking" onOpen={opens('jogos', data.players)} value={data.games} />
      <Summary icon={Trophy} label="Pontos por pessoa" note="Média, contando quem não jogou" onOpen={opens('pontos', data.participants)}
        value={data.participants ? Math.round(data.points / data.participants) : 0} />
      <Summary icon={Star} label="Estrelas" note="Somando todos os participantes" onOpen={opens('estrelas', data.players)} value={data.stars} />
    </section>
  );
}
