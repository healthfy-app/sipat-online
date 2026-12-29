import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';

/** Going away with a character that was not kept: who is not used to it does not know that it would be lost. */
export function LeaveDialog({ busy, onSave, onLeave, onClose }: { busy: boolean; onSave: () => void; onLeave: () => void; onClose: () => void }) {
  return <Dialog busy={busy} description="Você mudou o boneco e ainda não salvou." onClose={onClose} size="sm" title="Salvar o seu boneco?">
    <DialogActions>
      <Button disabled={busy} onClick={onLeave} variant="outline">Sair sem salvar</Button>
      <Button data-autofocus disabled={busy} onClick={onSave}>{busy ? 'Salvando…' : 'Salvar'}</Button>
    </DialogActions>
  </Dialog>;
}
