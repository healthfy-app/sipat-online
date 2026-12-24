import { Plus } from 'lucide-react';
import type { PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { CountUp } from '@/components/ui/count-up';
import { Hero, HeroCopy, heroActionPrimary, heroEyebrow, HeroLead, HeroStats, heroTitle, HeroToolbar } from '@/components/ui/hero';
import { pluralize } from '@/courseEditor/courseFormat';

type Props = {
  companies: PlatformCompanyOverview[];
  isLoading: boolean;
  /** How many the filters leave on the list; null while nothing is filtered. */
  shown: number | null;
  onCreate: () => void;
};

/** The top of Empresas: what is running, in numbers, and the way to a new company. */
export default function CompaniesHero({ companies, isLoading, shown, onCreate }: Props) {
  // the numbers of the top speak of what is running: an inactive company and its people are out of them
  // a demonstration is no client: it has a count of its own
  const running = companies.filter((company) => company.isActive && !company.isDemo);
  const demos = companies.filter((company) => company.isActive && company.isDemo).length;
  const stopped = companies.filter((company) => !company.isActive).length;
  const participants = running.reduce((sum, company) => sum + company.employeeCount, 0);

  return (
    <Hero>
      <HeroCopy>
        <p className={heroEyebrow}>Operação da plataforma</p>
        <h1 className={heroTitle}>Empresas</h1>
        <HeroLead>{isLoading ? 'Carregando empresas...'
          : shown !== null ? `${shown} de ${companies.length} exibidas`
            : `${pluralize(running.length, 'empresa ativa', 'empresas ativas')} na plataforma`}</HeroLead>
        {!isLoading && <HeroStats aria-label="Resumo das empresas">
          <li><strong><CountUp value={running.length} /></strong> {running.length === 1 ? 'empresa ativa' : 'empresas ativas'}</li>
          <li><strong><CountUp value={participants} /></strong> {participants === 1 ? 'participante' : 'participantes'}</li>
          {demos > 0 && <li className="opacity-70"><strong><CountUp value={demos} /></strong> de demonstração</li>}
          {stopped > 0 && <li className="opacity-70"><strong><CountUp value={stopped} /></strong> {stopped === 1 ? 'inativa' : 'inativas'}</li>}
        </HeroStats>}
      </HeroCopy>
      <HeroToolbar>
        <Button className={heroActionPrimary} onClick={onCreate}><Plus /> Nova empresa</Button>
      </HeroToolbar>
    </Hero>
  );
}
