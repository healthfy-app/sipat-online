import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import LearnerButton from '../LearnerButton';

/** Quiet while it saves by itself: only someone waiting on a save, or a save that failed, is told. */
export function DaySaveNotice({ saving, waiting, failed, message, changed, onRetry }: {
  saving: boolean; waiting: boolean; failed: boolean; message: string;
  /** The day changed and was read again: said here, with nothing to try again. */
  changed: string; onRetry: () => void;
}) {
  return (
    <div className="flex flex-wrap items-center gap-x-4 gap-y-2 [&:not(:has(:not(:empty)))]:hidden">
      <span className="text-[0.875rem] text-white/70 opacity-0 transition-[opacity] duration-300 ease-[ease] not-empty:opacity-100" role="status">
        {saving && (waiting || failed) ? 'Salvando seu progresso...' : failed ? message : changed}
      </span>
      {failed && <LearnerButton disabled={saving} onClick={onRetry}>Tentar salvar progresso</LearnerButton>}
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
