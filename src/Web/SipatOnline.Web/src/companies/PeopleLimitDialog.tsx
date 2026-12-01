import { useState, type FormEvent } from 'react';
import { changePeopleLimit, type PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';

export const whole = (value: number) => value.toLocaleString('pt-BR');

/** The limit in words: "limite de 600 pessoas", "sem limite de pessoas". */
export const limitText = (limit: number | null) => (limit === null ? 'sem limite de pessoas' : `limite de ${whole(limit)} ${limit === 1 ? 'pessoa' : 'pessoas'}`);

/** How many people the company has, of all it bought; in the colour of a warning once there is no place left. */
export function PeopleCount({ company, className }: { company: Pick<PlatformCompanyOverview, 'employeeCount' | 'maxPeople'>; className?: string }) {
  const limit = company.maxPeople ?? null;
  const full = limit !== null && company.employeeCount >= limit;
  return <span className={cn('inline-flex flex-wrap items-baseline justify-end gap-x-1.5 tabular-nums', className)} title={full ? 'A empresa chegou ao limite de pessoas' : undefined}>
    <strong className={cn('font-semibold', full && 'text-warning')}>{whole(company.employeeCount)}</strong>
    <span className="text-[0.8125rem] text-muted-foreground">{limit === null ? 'sem limite' : `de ${whole(limit)}`}</span>
  </span>;
}

/** Where the operation says how many people a company may have, as it was sold. `named` says which company, where the page does not. */
export default function PeopleLimitDialog({ company, named = false, onClose, onChanged }: {
  company: PlatformCompanyOverview; named?: boolean; onClose: () => void; onChanged: (limit: number | null) => void;
}) {
  const limit = company.maxPeople ?? null;
  const used = company.employeeCount;
  const [text, setText] = useState(limit === null ? '' : String(limit));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const next = text.trim() ? Number(text) : null;

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await changePeopleLimit(company.id, next);
      onChanged(next);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="Quantas pessoas podem ter acesso, como foi vendido, com administradores e coordenadores. Quem está inativo não conta." onClose={onClose} title={named ? `Limite de pessoas da ${company.name}` : 'Limite de pessoas'}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Field hint={`Em uso agora: ${whole(used)}. Em branco, sem limite.`} htmlFor="people-limit" label="Pessoas contratadas">
        <Input className="max-w-40" data-autofocus id="people-limit" inputMode="numeric" max={1000000} min={1} onChange={(event) => setText(event.target.value)} step={1} type="number" value={text} />
      </Field>
      {next !== null && next < used && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
        A empresa já tem {whole(used)}. Ninguém perde o acesso, mas ninguém novo entra até ficar abaixo de {whole(next)}.
      </p>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || next === limit} type="submit">{busy ? 'Salvando...' : 'Salvar limite'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
