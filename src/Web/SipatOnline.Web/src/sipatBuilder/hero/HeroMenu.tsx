import { Ban, Copy, FileDown, ImagePlus, MoreHorizontal } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { heroAction } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import type { BuilderMode } from '@/sipatBuilder/builderMode';
import { phoneAction } from './heroButtons';

/** "Mais ações": copying, the file, the cover and ending the training. */
export default function HeroMenu({ mode, units, canCopy, hasSipat, noDays, busy, ask, onCopy, onExport, onCover, onEnd, onMakeMine }: {
  mode: BuilderMode;
  /** How many units who is looking reaches. */
  units: number;
  canCopy: boolean; hasSipat: boolean; noDays: boolean; busy: boolean; ask: (lock: PlanLock) => void;
  onCopy: () => void; onExport: () => void; onCover: () => void; onEnd: () => void; onMakeMine: () => void;
}) {
  const { held, tasting, watched, cancelled } = mode;
  return (
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild><Button aria-label="Mais ações" className={cn(heroAction, phoneAction, 'min-[761px]:px-2.5')} disabled={busy} title="Mais ações" variant="ghost"><MoreHorizontal /> <span className="min-[761px]:hidden">Mais</span></Button></DropdownMenuTrigger>
      <DropdownMenuContent>
        {watched
          ? !held && <DropdownMenuItem onSelect={onMakeMine}><Copy /> {units === 1 ? 'Fazer um igual para a minha unidade' : 'Fazer um igual para as minhas unidades'}</DropdownMenuItem>
          : held
          ? <DropdownMenuItem onSelect={() => (tasting && canCopy ? onCopy() : ask('duplicate'))}><Copy /> Duplicar de outro treinamento <LockTag className="ml-auto" compact lock="duplicate" /></DropdownMenuItem>
          : canCopy && <DropdownMenuItem onSelect={onCopy}><Copy /> Duplicar de outro treinamento</DropdownMenuItem>}
        <DropdownMenuItem disabled={noDays} onSelect={onExport}><FileDown /> Exportar CSV</DropdownMenuItem>
        {hasSipat && !watched && (held
          ? <DropdownMenuItem onSelect={() => ask('cover')}><ImagePlus /> Capa do treinamento <LockTag className="ml-auto" compact lock="cover" /></DropdownMenuItem>
          : <DropdownMenuItem onSelect={onCover}><ImagePlus /> Capa do treinamento</DropdownMenuItem>)}
        {hasSipat && !cancelled && !watched && <>
          <DropdownMenuSeparator />
          <DropdownMenuItem onSelect={() => (held ? ask('stage') : onEnd())} variant="destructive"><Ban /> Encerrar este treinamento {held && <LockTag className="ml-auto" compact lock="stage" />}</DropdownMenuItem>
        </>}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
