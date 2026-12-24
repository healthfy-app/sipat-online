import { useState, type FormEvent } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { addPartnerManager, type PartnerOverview } from './api';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/** One more manager of a partner: they sign in on the partner's address. */
export default function AddManagerDialog({ partner, onClose, onAdded }: { partner: PartnerOverview; onClose: () => void; onAdded: (name: string) => Promise<void> }) {
  const [name, setName] = useState('');
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await addPartnerManager(partner.id, { name: name.trim(), login: login.trim(), password });
      await onAdded(name.trim());
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Dialog busy={busy} description={`Quem entra no painel da ${partner.name} e nas empresas dela.`} onClose={onClose} title="Adicionar gestor">
      <form className="grid gap-4" onSubmit={submit}>
        <ErrorNote>{error}</ErrorNote>
        <Field htmlFor="manager-name" label="Nome">
          <Input autoComplete="name" data-autofocus id="manager-name" maxLength={limits.personName} onChange={event => setName(event.target.value)} required value={name} />
        </Field>
        <Field htmlFor="manager-login" label="Login">
          <Input autoComplete="username" id="manager-login" maxLength={limits.login} onChange={event => setLogin(event.target.value)} required value={login} />
        </Field>
        <Field hint={`${passwordRulesHint} Entregue por um canal seguro.`} htmlFor="manager-password" label="Senha inicial">
          <Input autoComplete="new-password" id="manager-password" minLength={passwordMinLength} onChange={event => setPassword(event.target.value)} required type="password" value={password} />
        </Field>
        <DialogActions>
          <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
          <Button disabled={busy} type="submit">{busy ? 'Adicionando...' : 'Adicionar gestor'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
