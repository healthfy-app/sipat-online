import type { ComponentProps } from 'react';
import { Clock, Film, Gamepad2, Pencil } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { CountUp } from '@/components/ui/count-up';
import { HeroCopy, heroEyebrow, HeroLead, HeroStats, heroTitle } from '@/components/ui/hero';
import { extrasSuffix } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { isLocked, type PlanLock, whereItIs } from '@/plans/offers';
import { LockDot, LockTag } from '@/plans/PlanPieces';
import TrainingTitle from '@/trainings/TrainingTitle';
import type { totalsOf } from './builderDays';
import type { BuilderMode } from './builderMode';
import { formatSpan } from './model';
import type { AutoSaveState } from './useBuilderState';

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
        {label && <Badge variant={label.variant}>{label.text}</Badge>}
        {fixed && ready && <Badge variant="success">Pronto</Badge>}
        {watched && <Badge variant="outline">Da empresa</Badge>}
        {template && <Badge variant="outline">Sem empresa</Badge>}
        {canAutoSave && autoSave === 'saving'
          ? <Badge variant="outline">Salvando...</Badge>
          : dirty
            ? <Badge variant="outline">{canAutoSave ? (autoSave === 'failed' ? 'Não foi possível salvar sozinho: use Salvar rascunho' : 'Salvando em instantes...') : 'Alterações não salvas'}</Badge>
            : undelivered ? <Badge variant="warning">Participantes ainda não atualizados</Badge>
              : canAutoSave && autoSave === 'saved' && <Badge variant="outline">Rascunho salvo automaticamente</Badge>}
      </div>
      {/* on the board of who builds it, the list of videos says the same on the computer */}
      <HeroLead className={cn(stage === 'grid' && !fixed && !watched && 'min-[761px]:hidden', 'max-[760px]:text-[0.875rem] max-[760px]:leading-[1.45]')} keep>{watched ? 'Este treinamento é da empresa e também chega a outras pessoas. Aqui você vê a grade e acompanha quem é da sua unidade; quem muda é o administrador.' : fixed ? ready ? 'Montado pela SIPAT Online. Veja a grade de cada dia e, se for o que você procura, use na sua empresa.' : 'Preparado pela SIPAT Online para a sua empresa. Aqui você vê a grade de cada dia.' : stage === 'setup' ? 'Defina quando começa, quantos dias tem e o assunto de cada dia.' : 'Escolha um assunto para cada dia e confira os vídeos e os jogos.'}</HeroLead>
      {stage === 'grid' && <HeroStats aria-label="Resumo do treinamento" className="short:gap-x-3 max-[760px]:mt-1 max-[760px]:grid max-[760px]:basis-full max-[760px]:grid-cols-2 max-[760px]:gap-2 max-[760px]:*:min-w-0 max-[760px]:*:flex-wrap max-[760px]:*:rounded-xl max-[760px]:*:bg-muted max-[760px]:*:px-3 max-[760px]:*:py-2 max-[760px]:*:text-sm">
        <li><strong><CountUp duration={0.6} value={days} /></strong> {days === 1 ? 'dia' : 'dias'}</li>
        <li><Film aria-hidden="true" /><strong><CountUp duration={0.6} value={totals.videos} /></strong> {totals.videos === 1 ? 'vídeo' : 'vídeos'}{extrasSuffix(totals.extras)}</li>
        {company && isLocked(capabilities, 'games')
          ? <li><button className="m-0 inline-flex cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-inherit underline-offset-4 hover:underline" onClick={() => ask('games')} type="button"><Gamepad2 aria-hidden="true" />Jogos <LockTag compact lock="games" /></button></li>
          : <li><Gamepad2 aria-hidden="true" /><strong><CountUp duration={0.6} value={totals.games} /></strong> {totals.games === 1 ? 'jogo' : 'jogos'}</li>}
        <li><Clock aria-hidden="true" />{totals.time > 0 ? formatSpan(totals.time) : 'sem vídeos'}</li>
      </HeroStats>}
    </HeroCopy>
  );
}
