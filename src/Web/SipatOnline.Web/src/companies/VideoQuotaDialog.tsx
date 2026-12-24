import { useState, type FormEvent } from 'react';
import { changeVideoQuota } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { formatBytes } from '@/courseEditor/courseFormat';
import { getErrorMessage } from '@/lib/errorMessage';

/** The server's room and limits (CompanyVideoQuota): the standard, and what the operation may give. */
const standardGigabytes = 20;
const minimumGigabytes = 1;
const maximumGigabytes = 2000;
const bytesPerGigabyte = 1024 ** 3;

/** Where the operation says how much room a company has for its own videos, or puts the standard back. */
export default function VideoQuotaDialog({ companyId, room, onClose, onChanged }: {
  companyId: string; room: { usedBytes: number; quotaBytes: number }; onClose: () => void; onChanged: () => void;
}) {
  const current = room.quotaBytes / bytesPerGigabyte;
  const [text, setText] = useState(String(current));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const next = text.trim() ? Number(text) : null;

  async function save(gigabytes: number | null) {
    setBusy(true); setError('');
    try {
      await changeVideoQuota(companyId, gigabytes);
      onChanged();
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  function submit(event: FormEvent) {
    event.preventDefault();
    if (next !== null) void save(next);
  }

  return <Dialog busy={busy} description="Quanto a empresa pode guardar dos vídeos que ela mesma envia." onClose={onClose} title="Espaço de vídeos">
    <form className="grid gap-4" onSubmit={submit}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Field hint={`Em uso agora: ${formatBytes(room.usedBytes)}. De 1 a 2000 GB.`} htmlFor="video-quota" label="Espaço em GB">
        <Input className="max-w-40" data-autofocus id="video-quota" inputMode="numeric" max={maximumGigabytes} min={minimumGigabytes} onChange={event => setText(event.target.value)} step={1} type="number" value={text} />
      </Field>
      <Button className="justify-self-start" disabled={busy} onClick={() => void save(null)} size="sm" variant="outline">{`Usar o padrão (${standardGigabytes} GB)`}</Button>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || next === null || next === current} type="submit">{busy ? 'Salvando...' : 'Salvar espaço'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
