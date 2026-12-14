import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { say } from '@/signup/signupText';
import type { Asking } from './entryWords';

/** A change that deserves a second look: what it does is said before it is made, and what was refused stays here to be read. */
export function EntryChangeDialog({ asking, onClose, onConfirm }: { asking: Asking; onClose: () => void; onConfirm: () => Promise<void> }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function confirm() {
    setBusy(true); setError('');
    try {
      await onConfirm();
    } catch (failure) {
      setError(say(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description={asking.description} onClose={onClose} title={asking.title}>
    <div className="grid gap-4">
      <ul className="m-0 grid list-disc gap-1.5 pl-5 text-sm leading-relaxed text-muted-foreground">{asking.points.map(point => <li key={point}>{point}</li>)}</ul>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button data-autofocus={!asking.danger || undefined} disabled={busy} onClick={() => void confirm()} variant={asking.danger ? 'danger' : 'default'}>{busy ? 'Salvando...' : asking.confirm}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
