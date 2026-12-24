import { useState, type FormEvent } from 'react';
import { createPlatformOperator, type PlatformOperator } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/** Gives someone the whole platform: login, name and first password. */
export default function AddOperatorDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (operator: PlatformOperator) => void }) {
  const [displayName, setDisplayName] = useState('');
  const [loginIdentifier, setLoginIdentifier] = useState('');
  const [initialPassword, setInitialPassword] = useState('');
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState('');

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');
    setIsSaving(true);
    try {
      onCreated(await createPlatformOperator({ displayName: displayName.trim(), loginIdentifier: loginIdentifier.trim(), initialPassword }));
    } catch (saveError) {
      setError(getErrorMessage(saveError));
      setIsSaving(false);
    }
  }

  return (
    <Dialog busy={isSaving} description="Quem tem este acesso vê e altera todas as empresas da plataforma." onClose={onClose} title="Novo superusuário">
      <form className="grid gap-4" onSubmit={handleSubmit}>
        <ErrorNote>{error}</ErrorNote>
        <Field htmlFor="operator-name" label="Nome">
          <Input autoComplete="off" data-autofocus id="operator-name" maxLength={limits.personName} required value={displayName}
            onChange={(event) => setDisplayName(event.target.value)} />
        </Field>
        <Field hint="Use nome.sobrenome, sem acento." htmlFor="operator-login" label="Login">
          <Input autoCapitalize="none" autoComplete="off" id="operator-login" maxLength={limits.login} required spellCheck={false} value={loginIdentifier}
            onChange={(event) => setLoginIdentifier(event.target.value)} />
        </Field>
        <Field hint={`${passwordRulesHint} Entregue por um canal seguro.`} htmlFor="operator-password" label="Senha">
          <Input autoComplete="new-password" id="operator-password" minLength={passwordMinLength} required type="password" value={initialPassword}
            onChange={(event) => setInitialPassword(event.target.value)} />
        </Field>
        <DialogActions>
          <Button disabled={isSaving} onClick={onClose} variant="outline">Cancelar</Button>
          <Button disabled={isSaving} type="submit">{isSaving ? 'Criando...' : 'Criar superusuário'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
