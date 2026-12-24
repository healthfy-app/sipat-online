import { Copy, Link2, Pencil } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { heroAction, heroActionTonal, HeroToolbar } from '@/components/ui/hero';
import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import type { BuilderMode } from '@/sipatBuilder/builderMode';
import { phoneAction } from './heroButtons';
import HeroMenu from './HeroMenu';
import HeroPublish from './HeroPublish';
import HeroSave from './HeroSave';

/** What is done with the training, on top of the board: the menu, saving, the link, the preview and publishing. */
export default function HeroActions({ mode, units, ready, readOnly, canCopy, hasSipat, noDays, emptyDraft, busy, doing, dirty, ask, explain, onCopy, onExport, onCover, onEnd, onSave, onShare, onMakeMine, onEdit, onPreview, onUse, onPublish }: {
  mode: BuilderMode;
  /** How many units who is looking reaches. */
  units: number;
  /** A ready training is on screen. */
  ready: boolean; readOnly: boolean; canCopy: boolean; hasSipat: boolean; noDays: boolean; emptyDraft: boolean;
  busy: boolean; doing: 'saving' | 'updating' | null; dirty: boolean;
  ask: (lock: PlanLock) => void; explain: (lock: 'closed') => void;
  onCopy: () => void; onExport: () => void; onCover: () => void; onEnd: () => void; onSave: () => void; onShare: () => void; onMakeMine: () => void;
  onEdit: () => void; onPreview: () => void; onUse: () => void;
  /** Asks to publish, after what is missing on the days is checked. */
  onPublish: () => void;
}) {
  const { held, fixed, watched, published } = mode;
  return (
    <HeroToolbar className="ml-auto max-[760px]:order-last max-[760px]:ml-0 max-[760px]:grid max-[760px]:w-full max-[760px]:grid-cols-[auto_minmax(0,1fr)] max-[760px]:gap-2">
      <HeroMenu ask={ask} busy={busy} canCopy={canCopy} hasSipat={hasSipat} mode={mode} noDays={noDays} onCopy={onCopy} onCover={onCover} onEnd={onEnd} onExport={onExport}
        onMakeMine={onMakeMine} units={units} />
      {!fixed && !watched && <HeroSave ask={ask} busy={busy} dirty={dirty} doing={doing} mode={mode} onSave={onSave} />}
      {published && <Button className={cn(heroAction, phoneAction, 'min-[761px]:max-[1365px]:px-2.5')} disabled={busy} onClick={onShare} title="Copiar link" variant="outline"><Link2 /> <span className="min-[761px]:max-[1365px]:sr-only">Copiar link</span></Button>}
      {watched && !held && <Button className={cn(heroActionTonal, phoneAction)} disabled={busy} onClick={onMakeMine} variant="outline"><Copy /> Fazer um igual</Button>}
      {/* who builds it opens the full editor from the list of videos ("Mais opções"); without that list, from here */}
      {fixed && !watched && <Button className={cn(heroActionTonal, phoneAction, 'max-[760px]:hidden')} disabled={busy || noDays} onClick={onEdit} variant="outline"><Pencil /> Editar treinamento {held && <LockTag compact lock="grid" />}</Button>}
      <HeroPublish ask={ask} busy={busy} emptyDraft={emptyDraft} explain={explain} mode={mode} noDays={noDays} onPreview={onPreview} onPublish={onPublish} onUse={onUse}
        readOnly={readOnly} ready={ready} />
    </HeroToolbar>
  );
}
