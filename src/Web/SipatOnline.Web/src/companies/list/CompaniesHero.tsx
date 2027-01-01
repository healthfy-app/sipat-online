import { Plus } from 'lucide-react';
import type { PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Hero, HeroCopy, heroActionPrimary, heroEyebrow, HeroLead, HeroStats, heroTitle, HeroToolbar } from '@/components/ui/hero';
import { pluralize } from '@/courseEditor/courseFormat';
import { DrillStat } from '@/drill/DrillStat';
import { isRunning, type StatusFilter } from './companiesView';

type Props = {
  companies: PlatformCompanyOverview[];
  isLoading: boolean;
  /** How many the filters leave on the list; null while nothing is filtered. */
  shown: number | null;
  onCreate: () => void;
  /** The companies a number counts are the ones of the list below. */
  onShow: (status: StatusFilter) => void;
  onPeople: () => void;
};

/** The top of Empresas: what is running, in numbers that show what they count, and the way to a new company. */
export default function CompaniesHero({ companies, isLoading, shown, onCreate, onShow, onPeople }: Props) {
  // the numbers of the top speak of what is running: an inactive company and its people are out of them
  // a demonstration is no client: it has a count of its own
  const running = companies.filter(isRunning);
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
          <DrillStat onOpen={() => onShow('active')} says="Ver só estas empresas" value={running.length}>{running.length === 1 ? 'empresa ativa' : 'empresas ativas'}</DrillStat>
          <DrillStat onOpen={onPeople} value={participants}>{participants === 1 ? 'participante' : 'participantes'}</DrillStat>
          {demos > 0 && <DrillStat className="opacity-70" onOpen={() => onShow('demo')} says="Ver só estas empresas" value={demos}>de demonstração</DrillStat>}
          {stopped > 0 && <DrillStat className="opacity-70" onOpen={() => onShow('inactive')} says="Ver só estas empresas" value={stopped}>{stopped === 1 ? 'inativa' : 'inativas'}</DrillStat>}
        </HeroStats>}
      </HeroCopy>
      <HeroToolbar>
        <Button className={heroActionPrimary} onClick={onCreate}><Plus /> Nova empresa</Button>
      </HeroToolbar>
    </Hero>
  );
}
