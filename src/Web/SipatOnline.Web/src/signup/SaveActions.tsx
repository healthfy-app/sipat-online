import { FormDialogActions } from '@/components/ui/form-dialog-actions';

/** The foot of the dialogs that correct what is already there. */
export function SaveActions({ busy, onClose }: { busy: boolean; onClose: () => void }) {
  return <FormDialogActions action="Salvar" busy={busy} busyAction="Salvando..." onCancel={onClose} />;
}
