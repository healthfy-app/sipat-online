import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';

interface FormDialogActionsProps {
  /** While sending: both buttons wait and the second says so. */
  busy: boolean;
  /** What keeps the form from being sent, besides `busy`. */
  disabled?: boolean;
  onCancel: () => void;
  action: string;
  busyAction: string;
  variant?: 'default' | 'danger';
  autoFocus?: boolean;
}

/** The foot of a dialog that is a form: "Cancelar" and the button that sends it. */
export function FormDialogActions({ busy, disabled = false, onCancel, action, busyAction, variant, autoFocus }: FormDialogActionsProps) {
  return <DialogActions>
    <Button disabled={busy} onClick={onCancel} variant="outline">Cancelar</Button>
    <Button data-autofocus={autoFocus || undefined} disabled={busy || disabled} type="submit" variant={variant}>{busy ? busyAction : action}</Button>
  </DialogActions>;
}
