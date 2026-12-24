import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';

/** Quiet while it saves by itself: only someone waiting on a save, or a save that failed, is told. */
export function DaySaveNotice({ saving, waiting, failed, message, changed, onRetry }: {
  saving: boolean; waiting: boolean; failed: boolean; message: string;
  /** The day changed and was read again: said here, with nothing to try again. */
  changed: string; onRetry: () => void;
}) {
  return (
    <div className="day-notices">
      <span className="day-save" role="status">
        {saving && (waiting || failed) ? 'Salvando seu progresso...' : failed ? message : changed}
      </span>
      {failed && <button className="button button-secondary" disabled={saving}
        onClick={onRetry} type="button">Tentar salvar progresso</button>}
    </div>
  );
}

export function UnsavedExitDialog({ saving, onStay, onLeave, onRetry }: {
  saving: boolean; onStay: () => void; onLeave: () => void; onRetry: () => void;
}) {
  return (
    <Dialog
      busy={saving}
      description="Não conseguimos salvar o que você assistiu agora há pouco. Se sair agora, essa parte do vídeo não vai contar."
      onClose={onStay}
      size="sm"
      title="Seu progresso não foi salvo"
    >
      <DialogActions>
        <Button disabled={saving} onClick={onLeave} variant="outline">
          Sair sem salvar
        </Button>
        <Button data-autofocus disabled={saving} onClick={onRetry}>
          {saving ? 'Salvando...' : 'Tentar de novo'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
