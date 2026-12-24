import { ArrowLeft, ArrowRight, Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { alert } from './drawStepStyles';

/** The buttons of the draw editor: the way through the steps, and taking out a draw that waits, asked twice. */
export function DrawEditorFooter({ failure, removing, busy, editing, step, last, liveNow, waiting, onKeep, onRemove, onTakeOut, onClose, onBack, onNext }: {
  failure: string;
  removing: boolean;
  busy: boolean;
  editing: boolean;
  step: number;
  last: boolean;
  liveNow: boolean;
  /** The urn is not counted yet: the steps after the first wait for it. */
  waiting: boolean;
  onKeep: () => void;
  onRemove: () => void;
  onTakeOut: () => void;
  onClose: () => void;
  onBack: () => void;
  onNext: () => void;
}) {
  const action = !last ? 'Continuar' : liveNow ? (busy ? 'Começando...' : 'Começar o sorteio') : busy ? 'Salvando...' : editing ? 'Salvar sorteio' : 'Criar sorteio';
  return (
    /* the buttons stay in sight while a long step scrolls */
    <footer className="sticky bottom-0 z-10 -mx-5 -mb-5 mt-6 flex flex-wrap items-center justify-end gap-2 border-t border-border bg-card px-5 py-4">
      {failure && <p className={cn(alert, 'basis-full')} role="alert">{failure}</p>}
      {removing ? <>
        <p className="m-0 mr-auto text-sm font-medium">Tirar este sorteio do treinamento?</p>
        <Button disabled={busy} onClick={onKeep} variant="outline">Não, manter</Button>
        <Button disabled={busy} onClick={onRemove} variant="danger">{busy ? 'Tirando...' : 'Tirar sorteio'}</Button>
      </> : <>
        {editing && <Button className="mr-auto text-destructive hover:bg-destructive-soft hover:text-destructive" disabled={busy} onClick={onTakeOut} variant="ghost"><Trash2 aria-hidden="true" />Tirar sorteio</Button>}
        {step === 0
          ? <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
          : <Button disabled={busy} onClick={onBack} variant="outline"><ArrowLeft aria-hidden="true" />Voltar</Button>}
        <Button className={cn(last && liveNow && 'bg-signal text-forest-deep hover:bg-signal/90')} disabled={busy || waiting} onClick={onNext}>
          {action}{!last && <ArrowRight aria-hidden="true" />}
        </Button>
      </>}
    </footer>
  );
}
