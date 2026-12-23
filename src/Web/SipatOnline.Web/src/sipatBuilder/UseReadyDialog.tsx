import { Rocket } from 'lucide-react';
import { useState } from 'react';
import { brasiliaToday } from '@/access/dates';
import { takeReadyTraining, type ReadyTraining } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field, Switch } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { isValidDate, shortDate } from './model';
import { datesFrom, nextMonday } from './readyModel';

/** Takes a training of the operation as it is: only when it starts is the company's to say, and it is published at once. */
export default function UseReadyDialog({ ready, onClose, onTaken }: {
  ready: ReadyTraining; onClose: () => void;
  /** It is out for the participants, with this id. */
  onTaken: (sipatId: string) => void;
}) {
  const [first, setFirst] = useState(() => nextMonday());
  const [weekdaysOnly, setWeekdaysOnly] = useState(true);
  const [limit, setLimit] = useState('');
  const [opensByDay, setOpensByDay] = useState(ready.opensByDay === true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const dates = isValidDate(first) ? datesFrom(first, ready.days.length, weekdaysOnly) : [];
  const last = dates[dates.length - 1] ?? '';
  const early = isValidDate(limit) && !!last && limit < last;

  async function take() {
    setBusy(true); setError('');
    try {
      onTaken(await takeReadyTraining({ courseId: ready.courseId, startsOn: first, endsOn: isValidDate(limit) ? limit : null, weekdaysOnly, opensByDay }));
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="O treinamento entra inteiro, é publicado na hora e aparece para todos os participantes da sua empresa." onClose={onClose} title={`Usar "${ready.title}"`}>
    <div className="grid gap-4">
      <div className="grid gap-4 sm:grid-cols-2">
        <Field htmlFor="ready-first" label="Primeiro dia"><Input data-autofocus disabled={busy} id="ready-first" min={brasiliaToday()} onChange={event => setFirst(event.target.value)} type="date" value={first} /></Field>
        <Field error={early ? 'A data limite não pode ser antes do último dia.' : undefined} htmlFor="ready-limit" label="Data limite (opcional)">
          <Input aria-invalid={early} disabled={busy} id="ready-limit" min={last || undefined} onChange={event => setLimit(event.target.value)} type="date" value={limit} />
        </Field>
      </div>
      <div className="grid gap-2">
        <Switch checked={weekdaysOnly} disabled={busy} id="ready-weekdays" label="Só dias úteis" onChange={event => setWeekdaysOnly(event.target.checked)} />
        <Switch checked={opensByDay} description="Os próximos dias ficam com cadeado até a data deles. Os anteriores continuam abertos." disabled={busy} id="ready-by-day"
          label="Cada dia abre na sua data" onChange={event => setOpensByDay(event.target.checked)} />
      </div>
      <ol aria-label="Como fica" className="m-0 grid max-h-64 list-none gap-px overflow-y-auto rounded-lg border border-border bg-border p-0">
        {ready.days.map((day, index) => <li className="grid grid-cols-[4.75rem_minmax(0,1fr)] items-baseline gap-3 bg-card px-3 py-2 text-sm leading-snug" key={index}>
          <span className="font-semibold text-primary tabular-nums">{dates[index] ? shortDate(dates[index]) : `Dia ${index + 1}`}</span>
          <span className="min-w-0 break-words">{day.title}</span>
        </li>)}
      </ol>
      <p className="m-0 text-sm leading-snug text-muted-foreground">Confira: depois de publicado, as datas e a liberação dos conteúdos não mudam no seu plano.</p>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Voltar</Button>
        <Button disabled={busy || dates.length === 0 || early || first < brasiliaToday()} onClick={() => void take()}><Rocket /> {busy ? 'Publicando...' : 'Publicar treinamento'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
