import { useState, type FormEvent } from 'react';
import { resetEmployeePassword } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { pluralize } from '@/courseEditor/courseFormat';
import { getErrorMessage } from '@/lib/errorMessage';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { named, type AccountDialogProps, type AccountTarget } from './accountDialog';
import { LeftOutList } from './LeftOutList';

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
      <LeftOutList onClose={() => done(changed)} people={failed.map(({ person, reason }) => ({ id: person.id, name: person.displayName ?? 'Colaborador', reason, mark: 'name' }))} />
    </Dialog>;
  }

  return <Dialog busy={busy} description={named(people, 'pessoa', 'pessoas')} onClose={onClose} title="Redefinir senha">
    <form className="grid gap-4" onSubmit={event => void reset(event)}>
      <ErrorNote>{error}</ErrorNote>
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
