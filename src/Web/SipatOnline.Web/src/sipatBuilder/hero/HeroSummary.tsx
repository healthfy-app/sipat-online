import type { ComponentProps } from 'react';
import { Pencil } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { HeroCopy, heroEyebrow, HeroLead, heroTitle } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import { type isLocked, type PlanLock, whereItIs } from '@/plans/offers';
import { LockDot } from '@/plans/PlanPieces';
import TrainingTitle from '@/trainings/TrainingTitle';
import type { totalsOf } from '@/sipatBuilder/builderDays';
import type { BuilderMode } from '@/sipatBuilder/builderMode';
import HeroBadges from './HeroBadges';
import HeroTotals from './HeroTotals';
import type { AutoSaveState } from '@/sipatBuilder/useBuilderState';

/** What the board says of the training under its name. */
function leadText({ watched, fixed }: BuilderMode, ready: boolean, stage: 'setup' | 'grid'): string {
  if (watched) return 'Este treinamento é da empresa e também chega a outras pessoas. Aqui você vê a grade e acompanha quem é da sua unidade; quem muda é o administrador.';
  if (fixed) return ready ? 'Montado pela SIPAT Online. Veja a grade de cada dia e, se for o que você procura, use na sua empresa.' : 'Preparado pela SIPAT Online para a sua empresa. Aqui você vê a grade de cada dia.';
  return stage === 'setup' ? 'Defina quando começa, quantos dias tem e o assunto de cada dia.' : 'Escolha um assunto para cada dia e confira os vídeos e os jogos.';
}

/** The training's name, where it stands, whether it is saved and what its days add up to. */
export default function HeroSummary({ mode, stage, name, ready, canRename, nameMissing, label, canAutoSave, autoSave, dirty, undelivered, days, totals, capabilities, ask, onRename }: {
  mode: BuilderMode; stage: 'setup' | 'grid'; name: string; ready: boolean; canRename: boolean; nameMissing: boolean;
  label: { text: string; variant: ComponentProps<typeof Badge>['variant'] } | null;
  canAutoSave: boolean; autoSave: AutoSaveState; dirty: boolean; undelivered: boolean;
  days: number; totals: ReturnType<typeof totalsOf>; capabilities: Parameters<typeof isLocked>[0];
  ask: (lock: PlanLock) => void; onRename: (title: string) => Promise<void> | undefined;
}) {
  const { template, isNew, company, fixed, watched, cancelled } = mode;
  return (
    <HeroCopy className={cn('max-[760px]:gap-2', stage === 'grid' && 'min-[761px]:flex-[1_1_27rem] short:flex-[1_1_20rem] short:gap-y-0.5')}>
      <p className={heroEyebrow}>{template ? 'Template' : fixed && ready ? 'Treinamento pronto' : 'Treinamento'}</p>
      <div className="flex min-w-0 flex-[0_0_100%] flex-wrap items-center gap-x-2.5 gap-y-1.5 short:gap-x-1.5 short:gap-y-0.5 max-[760px]:min-w-0 max-[760px]:basis-full max-[760px]:gap-x-2 max-[760px]:gap-y-1.5">
        <TrainingTitle className={cn(heroTitle, 'short:text-[1.125rem] min-[761px]:max-[1365px]:text-base/[1.5] max-[760px]:text-[1.5rem]')} editable={canRename} fallback={isNew && stage === 'setup' ? 'Novo treinamento' : 'Treinamento'}
          invalid={nameMissing} onCommit={onRename} value={isNew && stage === 'setup' ? '' : name} />
        {fixed && !watched && !cancelled && <Button aria-label={`Renomear o treinamento, disponível ${whereItIs('grid')}`} className="relative max-[760px]:-my-1.5 max-[760px]:size-11 max-[760px]:min-h-11" onClick={() => ask('grid')} size="icon-sm" title={`Renomear (${whereItIs('grid')})`} variant="ghost"><Pencil /><LockDot className="max-[760px]:right-2 max-[760px]:bottom-2" lock="grid" /></Button>}
        <HeroBadges autoSave={autoSave} canAutoSave={canAutoSave} dirty={dirty} label={label} mode={mode} ready={ready} undelivered={undelivered} />
      </div>
      {/* on the board of who builds it, the list of videos says the same on the computer */}
      <HeroLead className={cn(stage === 'grid' && !fixed && !watched && 'min-[761px]:hidden', 'max-[760px]:text-[0.875rem] max-[760px]:leading-[1.45]')} keep>{leadText(mode, ready, stage)}</HeroLead>
      {stage === 'grid' && <HeroTotals ask={ask} capabilities={capabilities} company={company} days={days} totals={totals} />}
    </HeroCopy>
  );
}
