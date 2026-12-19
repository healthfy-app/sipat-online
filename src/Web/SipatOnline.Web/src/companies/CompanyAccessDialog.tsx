import { useState, type FormEvent } from 'react';
import { changeCompanyAccess } from '@/api';
import { addDays, brasiliaToday, dayLabel } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';

/** The longest reason the server keeps. */
export const reasonLength = 200;

/**
 * Where the operation says the last day a company is open: a date, "+30 dias" from today in Brasília, or no term at all, with a
 * short reason that stays in the history. A day in the past closes the company at once. Used by the company's menu and by its lifecycle section.
 */
export default function CompanyAccessDialog({ companyId, companyName, accessUntil, proposed, isDemo = false, onSaved, onClose }: {
  companyId: string;
  companyName: string;
  /** The last day it is open now (yyyy-MM-dd); null is no term. */
  accessUntil: string | null;
  /** The day the field starts with, when it is not the current one (a move of the lifecycle opens a company with today + 30). */
  proposed?: string;
  /** A demonstration is never closed: a day in the past is refused here. */
  isDemo?: boolean;
  onSaved: (accessUntil: string | null) => void;
  onClose: () => void;
}) {
  const [day, setDay] = useState(proposed ?? accessUntil ?? '');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const next = day || null;
  const today = brasiliaToday();
  const isPast = next !== null && next < today;
  const refused = isDemo && isPast;

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      const saved = await changeCompanyAccess(companyId, next, reason);
      onSaved(saved.accessUntil ?? null);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="O último dia em que a empresa fica aberta. Depois dele, só os administradores entram, e só para ler e baixar." onClose={onClose} title={`Prazo de uso da ${companyName}`}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Field hint={accessUntil ? `Hoje: aberta até ${dayLabel(accessUntil)}.` : 'Hoje: sem prazo.'} htmlFor="access-until" label="Aberta até">
        <div className="flex flex-wrap items-center gap-2">
          <Input className="w-auto" data-autofocus id="access-until" onChange={event => setDay(event.target.value)} type="date" value={day} />
          <Button disabled={busy} onClick={() => setDay(addDays(today, 30))} type="button" variant="outline">+30 dias</Button>
          <Button disabled={busy} onClick={() => setDay('')} type="button" variant="outline">Sem prazo</Button>
        </div>
      </Field>
      {next === null && <p className="m-0 text-sm text-muted-foreground" role="status">Sem prazo, a empresa nunca fecha.</p>}
      {refused && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">Uma demonstração não é encerrada: escolha hoje ou um dia depois.</p>}
      {isPast && !refused && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
        Esse dia já passou: a empresa fecha agora. Só os administradores entram, e só para ler.
      </p>}
      <Field hint="Fica na história da empresa. Pode ficar em branco." htmlFor="access-reason" label="Motivo">
        <Input id="access-reason" maxLength={reasonLength} onChange={event => setReason(event.target.value)} value={reason} />
      </Field>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || refused || next === accessUntil} type="submit">{busy ? 'Salvando...' : 'Salvar prazo'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
