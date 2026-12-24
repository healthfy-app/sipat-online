import { useState, type FormEvent } from 'react';
import { connectPaymentAccount, type PaymentAccount, type PaymentWays } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { KeySteps } from './KeySteps';
import { PasswordField } from './PasswordField';
import { everyWay, hasAnyWay, PaymentWaysFields } from './PaymentWaysFields';
import { useSending } from '@/lib/useSending';

/** The key is all Asaas asks for, and the rest is set up by the server. It never comes back: to change it is to paste another. */
export function ConnectAccountDialog({ ways: kept, onClose, onConnected }: {
  /** The ways of the account there is, when its key is being changed. */
  ways: PaymentWays | null; onClose: () => void; onConnected: (account: PaymentAccount) => void;
}) {
  const [apiKey, setApiKey] = useState('');
  const [ways, setWays] = useState(kept ?? everyWay);
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending();
  const ready = apiKey.trim() && password.trim() && hasAnyWay(ways);

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (ready) void send(async () => onConnected(await connectPaymentAccount({ ...ways, apiKey, password })));
  };

  return <Dialog busy={busy} description="A chave fica cifrada no servidor e não aparece de novo nesta tela." onClose={onClose} size="md"
    title={kept ? 'Trocar a chave do Asaas' : 'Conectar o Asaas'}>
    <form className="grid gap-5" noValidate onSubmit={save}>
      <ErrorNote>{error}</ErrorNote>
      <KeySteps />
      <Field hint="Começa com $aact_. Só o administrador da conta consegue criar." htmlFor="payment-key" label="Chave de API">
        <Input autoComplete="new-password" data-autofocus id="payment-key" onChange={event => setApiKey(event.target.value)} type="password" value={apiKey} />
      </Field>
      {!kept && <PaymentWaysFields onChange={setWays} ways={ways} />}
      <PasswordField onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !ready} type="submit">{busy ? 'Conferindo com o Asaas...' : kept ? 'Trocar a chave' : 'Conectar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
