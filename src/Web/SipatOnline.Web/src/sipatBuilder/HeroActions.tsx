import { Ban, Copy, Eye, FileDown, ImagePlus, Link2, Lock, MoreHorizontal, Pencil, Rocket, Save } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import type { BuilderMode } from './builderMode';

/** On the phone (up to 760px) the hero buttons are 44px tall: "Mais" and "Salvar" share a row, the main action takes the next one. */
const phoneAction = 'max-[760px]:h-auto max-[760px]:min-h-11 max-[760px]:text-[0.9375rem]';
/**
 * A hero action that stands out from the white ones without being the main one: soft green. The hero paints its
 * buttons white with !important (OpsIdentity.css), so the classes carry the same parent to win over it.
 */
const heroTonal = '[.ops-hero-actions>&]:border-primary/35! [.ops-hero-actions>&]:bg-primary/10! [.ops-hero-actions>&]:text-primary! [.ops-hero-actions>&]:font-bold';
/** An action of the top row that is only its icon on the computer, so the row stays one line on a notebook; the phone has its name. */
const iconAction = 'min-[761px]:max-[1599px]:px-2.5!';
const iconName = 'min-[761px]:max-[1599px]:sr-only';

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
  const { template, held, tasting, fixed, watched, cancelled, published } = mode;
  return (
    <div className="ops-hero-actions ml-auto max-[760px]:order-last max-[760px]:ml-0 max-[760px]:grid! max-[760px]:w-full max-[760px]:grid-cols-[auto_minmax(0,1fr)] max-[760px]:gap-2">
      <DropdownMenu modal={false}>
        <DropdownMenuTrigger asChild><Button aria-label="Mais ações" className={cn(phoneAction, 'min-[761px]:px-2.5!')} disabled={busy} title="Mais ações" variant="ghost"><MoreHorizontal /> <span className="min-[761px]:hidden">Mais</span></Button></DropdownMenuTrigger>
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
      {/* a published training has one button, with one name: it saves the screen and then updates the participants (with nothing to save, it updates them again) */}
      {!fixed && !watched && <Button aria-busy={doing !== null} className={cn(phoneAction, published && 'min-[761px]:order-last max-[760px]:order-first max-[760px]:col-span-full')} disabled={busy || (!dirty && !published && !tasting)} onClick={() => void (tasting ? ask('grid') : onSave())} variant="outline">
        <Save /> {doing === 'saving' ? 'Salvando...' : doing === 'updating' ? (published ? 'Atualizando participantes...' : 'Publicando...')
          : template ? 'Salvar' : published ? 'Salvar e atualizar participantes' : 'Salvar rascunho'} {tasting && <LockTag compact lock="grid" />}
      </Button>}
      {published && <Button className={cn(phoneAction, 'min-[761px]:max-[1365px]:px-2.5!')} disabled={busy} onClick={onShare} title="Copiar link" variant="outline"><Link2 /> <span className="min-[761px]:max-[1365px]:sr-only">Copiar link</span></Button>}
      {watched && !held && <Button className={cn(phoneAction, heroTonal)} disabled={busy} onClick={onMakeMine} variant="outline"><Copy /> Fazer um igual</Button>}
      {/* who builds it opens the full editor from the list of videos ("Mais opções"); without that list, from here */}
      {fixed && !watched && <Button className={cn(phoneAction, heroTonal, 'max-[760px]:hidden')} disabled={busy || noDays} onClick={onEdit} variant="outline"><Pencil /> Editar treinamento {held && <LockTag compact lock="grid" />}</Button>}
      {/* a draft still has to be published, and a ready one taken */}
      {(!template && !cancelled && !published && !watched && (!fixed || ready))
        ? <>
          <Button className={cn(phoneAction, heroTonal, iconAction, !fixed && 'max-[760px]:col-span-full')} disabled={noDays} onClick={onPreview} title="Visão do participante" variant="outline"><Eye /> <span className={iconName}>Visão do participante</span></Button>
          {fixed
            ? <Button className={cn('ops-primary', phoneAction, 'max-[760px]:col-span-full max-[760px]:min-h-12 max-[760px]:text-base')} onClick={() => (readOnly ? explain('closed') : onUse())}>{readOnly ? <Lock /> : <Rocket />} Usar este treinamento</Button>
            : <Button className={cn('ops-primary', phoneAction, 'max-[760px]:col-span-full max-[760px]:min-h-12 max-[760px]:text-base')} disabled={busy || noDays} onClick={() => { if (readOnly) explain('closed'); else if (tasting) ask('grid'); else onPublish(); }}>{readOnly ? <Lock /> : <Rocket />} Publicar {tasting && <LockTag compact lock="grid" />}</Button>}
        </>
        : <Button className={cn(phoneAction, heroTonal, iconAction, 'min-[761px]:order-first max-[760px]:col-span-full')} disabled={noDays || emptyDraft} onClick={onPreview} title="Visão do participante" variant="outline"><Eye /> <span className={iconName}>Visão do participante</span></Button>}
    </div>
  );
}
