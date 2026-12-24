import { Eye, Lock, Rocket } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { heroActionPrimary, heroActionTonal } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import type { BuilderMode } from '@/sipatBuilder/builderMode';
import { iconAction, phoneAction } from './heroButtons';

const iconName = 'min-[761px]:max-[1599px]:sr-only';

/** The preview and, for what is still to go out, the main action: publishing it or taking the ready one. */
export default function HeroPublish({ mode, ready, readOnly, noDays, emptyDraft, busy, ask, explain, onPreview, onUse, onPublish }: {
  mode: BuilderMode;
  /** A ready training is on screen. */
  ready: boolean; readOnly: boolean; noDays: boolean; emptyDraft: boolean; busy: boolean;
  ask: (lock: PlanLock) => void; explain: (lock: 'closed') => void;
  onPreview: () => void; onUse: () => void; onPublish: () => void;
}) {
  const { template, tasting, fixed, watched, cancelled, published } = mode;
  return (
    !template && !cancelled && !published && !watched && (!fixed || ready)
      ? <>
        <Button className={cn(heroActionTonal, phoneAction, iconAction, !fixed && 'max-[760px]:col-span-full')} disabled={noDays} onClick={onPreview} title="Visão do participante" variant="outline"><Eye /> <span className={iconName}>Visão do participante</span></Button>
        {fixed
          ? <Button className={cn(heroActionPrimary, phoneAction, 'max-[760px]:col-span-full max-[760px]:min-h-12 max-[760px]:text-base')} onClick={() => (readOnly ? explain('closed') : onUse())}>{readOnly ? <Lock /> : <Rocket />} Usar este treinamento</Button>
          : <Button className={cn(heroActionPrimary, phoneAction, 'max-[760px]:col-span-full max-[760px]:min-h-12 max-[760px]:text-base')} disabled={busy || noDays} onClick={() => { if (readOnly) explain('closed'); else if (tasting) ask('grid'); else onPublish(); }}>{readOnly ? <Lock /> : <Rocket />} Publicar {tasting && <LockTag compact lock="grid" />}</Button>}
      </>
      : <Button className={cn(heroActionTonal, phoneAction, iconAction, 'min-[761px]:order-first max-[760px]:col-span-full')} disabled={noDays || emptyDraft} onClick={onPreview} title="Visão do participante" variant="outline"><Eye /> <span className={iconName}>Visão do participante</span></Button>
  );
}
