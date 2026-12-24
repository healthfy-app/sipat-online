import { useState, type FormEvent } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { createPartner } from './api';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

const keyOf = (name: string) => name.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()
  .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 40);

/** A new partner, with the address of its portal and its first manager. */
export default function CreatePartnerDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (name: string) => Promise<void> }) {
  const [name, setName] = useState('');
  const [key, setKey] = useState('');
  const [keyTouched, setKeyTouched] = useState(false);
  const [cnpj, setCnpj] = useState('');
  const [managerName, setManagerName] = useState('');
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const shownKey = keyTouched ? key : keyOf(name);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await createPartner({ key: shownKey, name: name.trim(), cnpj: cnpj.replace(/\D/g, ''), manager: { name: managerName.trim(), login: login.trim(), password } });
      await onCreated(name.trim());
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Dialog busy={busy} description="O revendedor ganha um endereço próprio, com a marca dele, e um painel com as empresas que cuida." onClose={onClose} title="Novo parceiro">
      <form className="grid gap-4" onSubmit={submit}>
        <ErrorNote>{error}</ErrorNote>
        <Field htmlFor="partner-name" label="Nome do parceiro">
          <Input data-autofocus id="partner-name" maxLength={limits.companyName} onChange={event => setName(event.target.value)} required value={name} />
        </Field>
        <div className="grid grid-cols-2 gap-3 max-sm:grid-cols-1">
          <Field hint={shownKey ? `${shownKey}.sipatonline.com` : 'O começo do endereço.'} htmlFor="partner-key" label="Endereço">
            <Input id="partner-key" maxLength={limits.companyKey} onChange={event => { setKeyTouched(true); setKey(keyOf(event.target.value)); }} required value={shownKey} />
          </Field>
          <Field htmlFor="partner-cnpj" label="CNPJ">
            <Input id="partner-cnpj" inputMode="numeric" maxLength={18} onChange={event => setCnpj(event.target.value)} required value={cnpj} />
          </Field>
        </div>
        <p className="m-0 pt-1 text-xs font-bold tracking-[0.08em] text-muted-foreground uppercase">Primeiro gestor</p>
        <Field htmlFor="partner-manager-name" label="Nome">
          <Input autoComplete="name" id="partner-manager-name" maxLength={limits.personName} onChange={event => setManagerName(event.target.value)} required value={managerName} />
        </Field>
        <div className="grid grid-cols-2 gap-3 max-sm:grid-cols-1">
          <Field htmlFor="partner-manager-login" label="Login">
            <Input autoComplete="username" id="partner-manager-login" maxLength={limits.login} onChange={event => setLogin(event.target.value)} required value={login} />
          </Field>
          <Field hint={passwordRulesHint} htmlFor="partner-manager-password" label="Senha inicial">
            <Input autoComplete="new-password" id="partner-manager-password" minLength={passwordMinLength} onChange={event => setPassword(event.target.value)} required type="password" value={password} />
          </Field>
        </div>
        <DialogActions>
          <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
          <Button disabled={busy} type="submit">{busy ? 'Criando...' : 'Criar parceiro'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
