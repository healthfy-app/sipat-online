import { Save } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { heroAction } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import type { BuilderMode } from '@/sipatBuilder/builderMode';
import { phoneAction } from './heroButtons';

/** Saving by hand. A published training has one button, with one name: it saves the screen and then updates the participants (with nothing to save, it updates them again). */
export default function HeroSave({ mode, busy, doing, dirty, ask, onSave }: {
  mode: BuilderMode; busy: boolean; doing: 'saving' | 'updating' | null; dirty: boolean; ask: (lock: PlanLock) => void; onSave: () => void;
}) {
  const { template, tasting, published } = mode;
  return (
    <Button aria-busy={doing !== null} className={cn(heroAction, phoneAction, published && 'min-[761px]:order-last max-[760px]:order-first max-[760px]:col-span-full')} disabled={busy || (!dirty && !published && !tasting)} onClick={() => void (tasting ? ask('grid') : onSave())} variant="outline">
      <Save /> {doing === 'saving' ? 'Salvando...' : doing === 'updating' ? (published ? 'Atualizando participantes...' : 'Publicando...')
        : template ? 'Salvar' : published ? 'Salvar e atualizar participantes' : 'Salvar rascunho'} {tasting && <LockTag compact lock="grid" />}
    </Button>
  );
}
