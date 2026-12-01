import { useState, type FormEvent, type ReactNode } from 'react';
import { deleteUsers, promoteToAdministrator, removeAdministrator, type DeletedUsers } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage, pluralize } from '@/courseEditor/courseFormat';

/** Who the action is about. The name is missing for someone chosen on another page of the list. */
export interface AccountTarget { id: string; displayName?: string }

interface AccountDialogProps {
  people: AccountTarget[];
  onClose: () => void;
  /** Something changed: the message for the page, which reloads its list. */
  onDone: (message: string) => void;
}

const named = (people: AccountTarget[], singular: string, plural: string) =>
  (people.length === 1 && people[0].displayName) || pluralize(people.length, singular, plural);

const ErrorNote = ({ children }: { children: ReactNode }) =>
  <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{children}</p>;

/** A collaborator (or several) starts administrating the company, with the account they already have. */
export function PromoteDialog({ people, onClose, onDone }: AccountDialogProps) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [left, setLeft] = useState(people);
  const changed = people.length - left.length;
  const message = (count: number) => `${(people.length === 1 && people[0].displayName) || pluralize(count, 'pessoa', 'pessoas')} agora ${count === 1 ? 'administra' : 'administram'} a empresa. Com a plataforma já aberta, a gestão aparece em até 5 minutos, ao atualizar a página.`;
  const close = () => (changed > 0 ? onDone(message(changed)) : onClose());

  async function promote() {
    setBusy(true); setError('');
    const failed: AccountTarget[] = [];
    let reason = '';
    for (const person of left) {
      try { await promoteToAdministrator(person.id); } catch (failure) { failed.push(person); reason = getErrorMessage(failure); }
    }
    setBusy(false);
    if (failed.length === 0) {
      onDone(message(people.length));
      return;
    }
    setLeft(failed);
    setError(people.length === 1 ? reason : `Não foi possível com ${failed.map(person => person.displayName ?? 'alguém de outra página').join(', ')}. ${reason}`);
  }

  return <Dialog busy={busy} description={named(people, 'colaborador', 'colaboradores')} onClose={close} title="Tornar administrador">
    <div className="grid gap-4">
      {error && <ErrorNote>{error}</ErrorNote>}
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Passa a cuidar da empresa: colaboradores, treinamentos e certificados.</li>
        <li>Continua com o mesmo login, a mesma senha e o mesmo andamento, e ainda faz os treinamentos.</li>
        <li>Sai da lista de colaboradores e deixa de contar no limite de acessos.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={close} variant="outline">{changed > 0 ? 'Fechar' : 'Cancelar'}</Button>
        <Button data-autofocus disabled={busy} onClick={() => void promote()}>{busy ? 'Salvando...' : error ? 'Tentar de novo' : 'Tornar administrador'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}

/** An administrator goes back to being a collaborator. */
export function DemoteDialog({ person, onClose, onDone }: { person: AccountTarget } & Omit<AccountDialogProps, 'people'>) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function demote() {
    setBusy(true); setError('');
    try {
      await removeAdministrator(person.id);
      onDone(`${person.displayName ?? 'A pessoa'} voltou para a lista de colaboradores.`);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description={person.displayName} onClose={onClose} title="Remover da administração">
    <div className="grid gap-4">
      {error && <ErrorNote>{error}</ErrorNote>}
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Deixa de ver a gestão da empresa e volta para a lista de colaboradores.</li>
        <li>Continua com o mesmo login, a mesma senha e o mesmo andamento.</li>
        <li>Volta a contar no limite de acessos.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button data-autofocus disabled={busy} onClick={() => void demote()}>{busy ? 'Salvando...' : 'Remover da administração'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}

const word = 'EXCLUIR';

/** Deleting for good. Who cannot be deleted is listed with the reason, instead of failing everyone. */
export function DeleteAccountsDialog({ people, onClose, onDone }: AccountDialogProps) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [typed, setTyped] = useState('');
  const [result, setResult] = useState<DeletedUsers | null>(null);
  const done = (outcome: DeletedUsers) => onDone(outcome.deleted === 0 ? ''
    : people.length === 1 && people[0].displayName ? `A conta de ${people[0].displayName} foi excluída.`
      : `${pluralize(outcome.deleted, 'pessoa excluída', 'pessoas excluídas')}.`);

  async function remove(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      const outcome = await deleteUsers(people.map(person => person.id));
      if (outcome.kept.length === 0) { done(outcome); return; }
      setResult(outcome);
    } catch (failure) {
      setError(getErrorMessage(failure));
    }
    setBusy(false);
  }

  if (result) {
    return <Dialog description={result.deleted > 0 ? `${pluralize(result.deleted, 'pessoa excluída', 'pessoas excluídas')}. Estas não puderam ser:` : 'Veja o motivo:'}
      onClose={() => done(result)} title={result.deleted > 0 ? 'Nem todos foram excluídos' : 'Não foi possível excluir'}>
      <div className="grid gap-4">
        <ul className="m-0 grid max-h-72 list-none gap-2 overflow-y-auto p-0">
          {result.kept.map(person => <li className="grid rounded-md bg-muted px-3 py-2 text-sm" key={person.id}>
            <strong>{person.name}</strong><span className="text-muted-foreground">{person.reason}</span>
          </li>)}
        </ul>
        <DialogActions><Button data-autofocus onClick={() => done(result)}>Entendi</Button></DialogActions>
      </div>
    </Dialog>;
  }

  return <Dialog busy={busy} description={named(people, 'pessoa', 'pessoas')} onClose={onClose} title="Excluir de vez">
    <form className="grid gap-4" onSubmit={event => void remove(event)}>
      {error && <ErrorNote>{error}</ErrorNote>}
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>A conta, o andamento, os pontos dos jogos e a foto são apagados. <strong>Não dá para desfazer.</strong></li>
        <li>O que foi escrito no chat e nos comentários fica, sem o nome.</li>
        <li>Quem já tem certificado não é excluído: o certificado prova o treinamento. Nesse caso, inative o acesso.</li>
      </ul>
      <Field htmlFor="delete-word" label={`Digite ${word} para confirmar`}>
        <Input autoCapitalize="characters" autoComplete="off" data-autofocus id="delete-word" onChange={event => setTyped(event.target.value)} value={typed} />
      </Field>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || typed.trim().toUpperCase() !== word} type="submit" variant="destructive">{busy ? 'Excluindo...' : 'Excluir de vez'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
