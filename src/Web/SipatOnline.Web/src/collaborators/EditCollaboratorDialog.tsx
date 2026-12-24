import { useState, type FormEvent } from 'react';
import type { CompanyRegistry, MovedCoordinator, ParticipantAccount, ParticipantProfile } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { changesOf, draftOf, saveChanges, type CollaboratorDraft } from './collaboratorChanges';
import { may } from './levels';
import { PasswordReplacement } from './PasswordReplacement';
import { ProfileFields } from './ProfileFields';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/**
 * Everything the administrator can correct about a collaborator in one place: name, login, a new password, whether the
 * access is active and, when the profile is known, registration number, e-mail, phone, unit and sector. Only what changed
 * is sent. Of who is above, only the record is theirs to correct: the login, the password and the access are not there.
 * The access of who administrates the company is given and taken elsewhere, never here.
 */

export default function EditCollaboratorDialog({ person, me, profile, registry, onClose, onSaved }: {
  person: ParticipantAccount; profile?: ParticipantProfile; profiles?: ParticipantProfile[]; registry?: CompanyRegistry | null;
  /** The account of whoever is signed in. */
  me?: string;
  onClose: () => void;
  /** `moved`: they changed unit and coordinate another, which is asked about next. */
  onSaved: (message: string, moved?: MovedCoordinator) => Promise<void>;
}) {
  const account = may(person, 'Account');
  const administrator = person.level === 'Administrator';
  const who = administrator ? 'administrador' : 'colaborador';
  // the link of a new password goes to the e-mail: an administrator's is not of another one to change
  const keepsEmail = administrator && !account && person.id !== me;
  const [draft, setDraft] = useState(() => draftOf(person, profile));
  const change = (part: Partial<CollaboratorDraft>) => setDraft(current => ({ ...current, ...part }));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const changed = changesOf(person, profile, draft);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!draft.name.trim() || !draft.login.trim()) { setError(`Informe o nome e o login do ${who}.`); return; }
    setBusy(true); setError('');
    const done: string[] = [];
    try {
      const moved = await saveChanges(person.id, draft, changed, done);
      await onSaved(`Dados de ${draft.name.trim()} atualizados (${done.join(', ')}).`, moved);
    } catch (failure) {
      // what was saved before the failure stays saved: say so, so the administrator does not repeat it
      setError(`${getErrorMessage(failure)}${done.length > 0 ? ` Já foi salvo: ${done.join(', ')}.` : ''}`);
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description={account ? undefined : 'Corrija o cadastro. O login, a senha e o acesso de um administrador são da SIPAT Online.'} onClose={onClose} title={`Editar ${who}`}>
    <form className="grid gap-3" onSubmit={save}>
      <ErrorNote>{error}</ErrorNote>
      <Field htmlFor="edit-name" label="Nome">
        <Input autoComplete="off" data-autofocus id="edit-name" maxLength={limits.personName} onChange={event => change({ name: event.target.value })} value={draft.name} />
      </Field>
      {account && <Field hint={`É o que o ${who} digita para entrar.`} htmlFor="edit-login" label="Login">
        <Input autoCapitalize="none" autoComplete="off" id="edit-login" maxLength={limits.login} onChange={event => change({ login: event.target.value })} value={draft.login} />
      </Field>}
      {profile && <ProfileFields draft={draft} keepsEmail={keepsEmail} onChange={change} profile={profile} registry={registry} />}
      {account && <PasswordReplacement onChange={password => change({ password })} value={draft.password} />}
      {account && !administrator && <label className="m-0 flex cursor-pointer items-center gap-2.5 text-sm font-medium">
        <input checked={draft.active} className="size-4 shrink-0 accent-primary" onChange={event => change({ active: event.target.checked })} type="checkbox" />
        <span>Acesso ativo <span className="font-normal text-muted-foreground">· desmarque para impedir a entrada, mantendo o histórico</span></span>
      </label>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !changed.any} type="submit">{busy ? 'Salvando...' : 'Salvar alterações'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
