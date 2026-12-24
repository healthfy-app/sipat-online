import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';

/** The foot of the dialogs that correct what is already there. */
export function SaveActions({ busy, onClose }: { busy: boolean; onClose: () => void }) {
  return <DialogActions>
    <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
    <Button disabled={busy} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
  </DialogActions>;
}
