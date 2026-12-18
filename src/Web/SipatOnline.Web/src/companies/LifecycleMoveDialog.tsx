import { useState, type FormEvent } from 'react';
import { changeCompanyAccess, changeEntry, type EntryRow, type PlatformCompanyOverview } from '@/api';
import { addDays, dayLabel } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { EntryChangeDialog } from '@/entries/EntryChangeDialog';
import { entriesChanged } from '@/entries/entryStatus';
import { askingOf, doneOf, type Asking, type EntryChange } from '@/entries/entryWords';
import CompanyAccessDialog, { reasonLength } from './CompanyAccessDialog';
import CompanyStatusDialog from './CompanyStatusDialog';
import type { LifeCompany } from './lifecycleLook';
import type { Move } from './lifecycleMoves';

/** The days a company is given when it gets a date or is opened again: the field starts there, and the operator may change it. */
const openingDays = 30;

/**
 * Asks before a move, saying what it does, and only then calls the route that already does it: the window of "Prazo de
 * uso", the one of Inativar and Reativar, or the one of Pendentes. What the server refuses stays in the window to be read,
 * and nothing on the screen moves.
 */
export default function LifecycleMoveDialog({ life, move, today, onDone, onClose }: {
  life: LifeCompany; move: Move; today: string; onDone: (message: string) => void; onClose: () => void;
}) {
  const { company, entry } = life;
  if (move === 'open' || move === 'reopen' || move === 'extend') {
    // Prorrogar adds to the current last day while it is ahead, as a renewal does; the others count from today
    const from = move === 'extend' && company.accessUntil && company.accessUntil > today ? company.accessUntil : today;
    return <CompanyAccessDialog accessUntil={company.accessUntil ?? null} companyId={company.id} companyName={company.name} isDemo={company.isDemo} onClose={onClose}
      onSaved={day => onDone(day ? `${company.name}: aberta até ${dayLabel(day)}.` : `${company.name}: sem prazo.`)} proposed={addDays(from, openingDays)} />;
  }
  if (move === 'deactivate' || move === 'reactivate') return <CompanyStatusDialog company={company} onChanged={onDone} onClose={onClose} />;
  if (move === 'close' || move === 'clear') return <TermDialog closing={move === 'close'} company={company} onClose={onClose} onDone={onDone} today={today} />;
  if (!entry) return null;

  const change: EntryChange = { row: entry, what: 'entry', to: move === 'letIn' ? 'Allowed' : 'Blocked' };
  return <EntryChangeDialog asking={askingOf(change) ?? letInAsking(entry, company)} onClose={onClose} onConfirm={async () => {
    await changeEntry(entry.id, change.to);
    window.dispatchEvent(new Event(entriesChanged));
    onDone(doneOf(change));
  }} />;
}

/** Letting in needs no second look in Pendentes; here every move asks, so it says what it does. */
function letInAsking(row: EntryRow, company: PlatformCompanyOverview): Asking {
  return {
    title: `Liberar a entrada da ${company.name}?`, description: 'A mesma liberação de Pendentes.', danger: false, confirm: 'Liberar a entrada',
    points: [
      'O portal abre para participantes e administradores.',
      company.accessUntil ? `O prazo continua o mesmo: aberta até ${dayLabel(company.accessUntil)}.` : `A empresa fica aberta por ${openingDays} dias, contados a partir de hoje.`,
      ...(row.payment === 'Pending' ? ['O pagamento continua pendente.'] : []),
    ],
  };
}

/** "Encerrar hoje" (the last day becomes yesterday, with a reason) and "Sem prazo" (no last day at all). */
function TermDialog({ company, closing, today, onDone, onClose }: {
  company: PlatformCompanyOverview; closing: boolean; today: string; onDone: (message: string) => void; onClose: () => void;
}) {
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const yesterday = addDays(today, -1);
  const isClosed = !!company.accessUntil && company.accessUntil < today;

  async function save(event: FormEvent) {
    event.preventDefault();
    if (closing && !reason.trim()) { setError('Diga o motivo. Ele fica na história da empresa.'); return; }
    setBusy(true); setError('');
    try {
      await changeCompanyAccess(company.id, closing ? yesterday : null, reason);
      onDone(closing ? `${company.name} foi encerrada. Só os administradores entram, e só para ler.` : `${company.name}: sem prazo.`);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  const points = closing
    ? [`O último dia passa a ser ontem, ${dayLabel(yesterday)}: a empresa fecha agora.`, 'Participantes e coordenadores não entram mais. Os administradores entram só para ler e baixar.', 'Nada é apagado: reabrir devolve tudo.']
    : ['A empresa fica sem prazo e nunca fecha.', ...(isClosed ? ['Ela abre de novo agora, para todos.'] : [])];
  return <Dialog busy={busy} description={closing ? 'Os relatórios e certificados ficam guardados.' : 'Você põe uma data de novo quando quiser.'} onClose={onClose}
    title={closing ? `Encerrar a ${company.name} hoje?` : `Deixar a ${company.name} sem prazo?`}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      <ul className="m-0 grid list-disc gap-1.5 pl-5 text-sm leading-relaxed text-muted-foreground">{points.map(point => <li key={point}>{point}</li>)}</ul>
      <Field hint={closing ? 'Obrigatório. Fica na história da empresa.' : 'Fica na história da empresa. Pode ficar em branco.'} htmlFor="lifecycle-reason" label="Motivo">
        <Input aria-required={closing || undefined} data-autofocus id="lifecycle-reason" maxLength={reasonLength} onChange={event => setReason(event.target.value)} value={reason} />
      </Field>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit" variant={closing ? 'danger' : 'default'}>{busy ? 'Salvando...' : closing ? 'Encerrar hoje' : 'Deixar sem prazo'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
