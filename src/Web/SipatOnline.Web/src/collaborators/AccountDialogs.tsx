import { useState, type FormEvent, type ReactNode } from 'react';
import { deleteUsers, promoteToAdministrator, removeAdministrator, resetEmployeePassword, type DeletedUsers } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { getErrorMessage } from '@/lib/errorMessage';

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
        <li>Continua na lista de colaboradores e no limite de acessos. Se coordenava uma unidade, deixa de coordenar: passa a alcançar todas.</li>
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
      onDone(`${person.displayName ?? 'A pessoa'} não administra mais a empresa.`);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description={person.displayName} onClose={onClose} title="Remover da administração">
    <div className="grid gap-4">
      {error && <ErrorNote>{error}</ErrorNote>}
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Deixa de ver a gestão da empresa e continua como colaborador. Pode passar a coordenar uma unidade.</li>
        <li>Continua com o mesmo login, a mesma senha e o mesmo andamento.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button data-autofocus disabled={busy} onClick={() => void demote()}>{busy ? 'Salvando...' : 'Remover da administração'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}

/** Takes people out: they lose the access and leave the list, and nothing is erased. Who cannot be is listed with the reason. */
/** How many passwords are set at the same time: each one is a hash on the server, and the list may have hundreds. */
const RESET_AT_ONCE = 4;

/**
 * The same new password for everyone chosen: how a load sent with the wrong passwords is put right in one go. Whoever
 * cannot have it changed here (an administrator, oneself) comes back with the reason, and the others are done.
 */
export function ResetPasswordsDialog({ people, onClose, onDone, companyId }: AccountDialogProps & { companyId?: string }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [password, setPassword] = useState('');
  const [progress, setProgress] = useState(0);
  const [failed, setFailed] = useState<{ person: AccountTarget; reason: string }[] | null>(null);
  const done = (count: number) => onDone(count === 0 ? ''
    : people.length === 1 && people[0].displayName ? `A senha de ${people[0].displayName} foi redefinida.`
      : `${pluralize(count, 'senha redefinida', 'senhas redefinidas')}.`);

  async function reset(event: FormEvent) {
    event.preventDefault();
    if (password.length < passwordMinLength) { setError(passwordRulesHint); return; }
    setBusy(true); setError(''); setProgress(0);
    const refused: { person: AccountTarget; reason: string }[] = [];
    let next = 0;
    const worker = async () => {
      while (next < people.length) {
        const person = people[next++];
        try { await resetEmployeePassword(person.id, password, companyId); } catch (failure) { refused.push({ person, reason: getErrorMessage(failure) }); }
        setProgress(value => value + 1);
      }
    };
    await Promise.all(Array.from({ length: Math.min(RESET_AT_ONCE, people.length) }, worker));
    setBusy(false);
    if (refused.length === 0) { done(people.length); return; }
    setFailed(refused);
  }

  if (failed) {
    const changed = people.length - failed.length;
    return <Dialog description={changed > 0 ? `${pluralize(changed, 'senha redefinida', 'senhas redefinidas')}. Estas não puderam ser:` : 'Veja o motivo:'}
      onClose={() => done(changed)} title={changed > 0 ? 'Nem todas foram redefinidas' : 'Não foi possível redefinir'}>
      <div className="grid gap-4">
        <ul className="m-0 grid max-h-72 list-none gap-2 overflow-y-auto p-0">
          {failed.map(({ person, reason }) => <li className="grid rounded-md bg-muted px-3 py-2 text-sm" key={person.id}>
            <strong>{person.displayName ?? 'Colaborador'}</strong><span className="text-muted-foreground">{reason}</span>
          </li>)}
        </ul>
        <DialogActions><Button data-autofocus onClick={() => done(changed)}>Entendi</Button></DialogActions>
      </div>
    </Dialog>;
  }

  return <Dialog busy={busy} description={named(people, 'pessoa', 'pessoas')} onClose={onClose} title="Redefinir senha">
    <form className="grid gap-4" onSubmit={event => void reset(event)}>
      {error && <ErrorNote>{error}</ErrorNote>}
      <p className="m-0 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm" role="note">
        {people.length === 1 ? 'A pessoa passa' : `As ${people.length.toLocaleString('pt-BR')} pessoas passam`} a entrar com esta senha, e quem estiver com a plataforma aberta precisa entrar de novo. Avise a nova senha.
      </p>
      <Field hint={passwordRulesHint} htmlFor="reset-password" label="Nova senha">
        <Input autoComplete="new-password" data-autofocus disabled={busy} id="reset-password" minLength={passwordMinLength} onChange={event => setPassword(event.target.value)} required value={password} />
      </Field>
      {busy && <p aria-live="polite" className="m-0 text-sm font-medium">Redefinindo… {progress} de {people.length}</p>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Redefinindo...' : 'Redefinir senha'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

export function DeleteAccountsDialog({ people, onClose, onDone }: AccountDialogProps) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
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

  return <Dialog busy={busy} description={named(people, 'pessoa', 'pessoas')} onClose={onClose} title="Excluir">
    <form className="grid gap-4" onSubmit={event => void remove(event)}>
      {error && <ErrorNote>{error}</ErrorNote>}
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Perde o acesso e sai da lista, e a vaga fica livre. Se coordena uma unidade, deixa de coordenar.</li>
        <li>O andamento e os certificados ficam guardados.</li>
        <li>Se precisar, dá para reativar: o cadastro fica entre os inativos.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button data-autofocus disabled={busy} type="submit" variant="danger">{busy ? 'Excluindo...' : 'Excluir'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
