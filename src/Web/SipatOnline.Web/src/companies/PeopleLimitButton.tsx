import { Users } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { changePeopleLimit, type PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';

const whole = (value: number) => value.toLocaleString('pt-BR');

/** How many of the places the company bought are taken, for the operator: it opens the window where the limit is changed. */
export default function PeopleLimitButton({ company, onChanged }: { company: PlatformCompanyOverview; onChanged: () => void }) {
  const [open, setOpen] = useState(false);
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const limit = company.maxPeople ?? null;
  const used = company.employeeCount;
  const next = text.trim() ? Number(text) : null;

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await changePeopleLimit(company.id, next);
      setOpen(false); onChanged();
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setBusy(false); }
  }

  return <>
    <Button className={limit !== null && used >= limit ? 'border-warning/50 text-warning' : undefined} size="sm" variant="outline"
      onClick={() => { setText(limit === null ? '' : String(limit)); setError(''); setOpen(true); }}>
      <Users /> {limit === null ? 'Sem limite de acessos' : `${whole(used)} de ${whole(limit)} acessos`}
    </Button>
    {open && <Dialog busy={busy} description="Quantos colaboradores podem ter acesso, como foi vendido. Administradores e inativos não contam." onClose={() => setOpen(false)} title="Limite de acessos">
      <form className="grid gap-4" onSubmit={(event) => void save(event)}>
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
        <Field hint={`Em uso agora: ${whole(used)}. Em branco, sem limite.`} htmlFor="people-limit" label="Acessos contratados">
          <Input className="max-w-40" data-autofocus id="people-limit" inputMode="numeric" max={1000000} min={1} onChange={(event) => setText(event.target.value)} step={1} type="number" value={text} />
        </Field>
        {next !== null && next < used && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
          A empresa já tem {whole(used)}. Ninguém perde o acesso, mas ninguém novo entra até ficar abaixo de {whole(next)}.
        </p>}
        <DialogActions>
          <Button disabled={busy} onClick={() => setOpen(false)} variant="outline">Cancelar</Button>
          <Button disabled={busy || next === limit} type="submit">{busy ? 'Salvando...' : 'Salvar limite'}</Button>
        </DialogActions>
      </form>
    </Dialog>}
  </>;
}
