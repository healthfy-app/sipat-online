import { Plus } from 'lucide-react';
import type { GamificationGameType } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Hero, HeroCopy, heroActionPrimary, heroEyebrow, HeroLead, heroTitle, HeroToolbar } from '@/components/ui/hero';
import { pluralize } from '@/courseEditor/courseFormat';
import type { CatalogDialog } from './catalogDialog';
import type { CatalogTab } from './CatalogToolbar';

/** The top of the library, with what the open tab creates. */
export default function CatalogHero({ trainings, tab, gameType, onCreate }: {
  trainings: number; tab: CatalogTab; gameType: GamificationGameType | undefined; onCreate: (dialog: CatalogDialog) => void;
}) {
  const primaryAction = {
    courses: <Button className={heroActionPrimary} onClick={() => onCreate({ kind: 'create' })}><Plus /> Criar treinamento</Button>,
    plans: undefined,
    videos: undefined,
    modules: <Button className={heroActionPrimary} onClick={() => onCreate({ kind: 'game', module: null, type: gameType })}><Plus /> Novo jogo</Button>,
  }[tab];

  return (
    <Hero>
      <HeroCopy>
        <p className={heroEyebrow}>Plataforma</p>
        <div className="flex flex-wrap items-center gap-3">
          <h1 className={heroTitle}>Conteúdos</h1>
          {import.meta.env.DEV && <Badge variant="outline">Apresentação demo</Badge>}
        </div>
        <HeroLead>{`${pluralize(trainings, 'treinamento', 'treinamentos')}, entre templates e os das empresas`}</HeroLead>
      </HeroCopy>
      {primaryAction && <HeroToolbar>{primaryAction}</HeroToolbar>}
    </Hero>
  );
}
