import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';

/** Confirming the load, trying again what stopped, and leaving: before anything was saved (`saved`) it is giving up. */
export function SheetActions({ saved, busy, ready, stopped, onClose, onFinish, onSave }: {
  saved: boolean; busy: boolean;
  /** The sheet was read, has someone to save and nothing left to say. */
  ready: boolean; stopped: boolean; onClose: () => void; onFinish: () => void; onSave: () => void;
}) {
  return <DialogActions>
    <Button disabled={busy} onClick={saved ? () => onFinish() : onClose} variant="outline">{saved ? 'Concluir' : 'Cancelar'}</Button>
    {!saved && <Button disabled={busy || !ready} onClick={onSave}>
      {busy ? 'Aguarde...' : 'Confirmar carga'}
    </Button>}
    {stopped && <Button disabled={busy} onClick={onSave}>Tentar de novo</Button>}
  </DialogActions>;
}
