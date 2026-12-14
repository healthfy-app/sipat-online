import { useState, type FormEvent } from 'react';
import { connectPaymentAccount, disconnectPaymentAccount, setPaymentWays, type PaymentAccount, type PaymentWays } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { KeySteps } from './KeySteps';
import { everyWay, hasAnyWay, PaymentWaysFields } from './PaymentWaysFields';

/** The key is all Asaas asks for, and the rest is set up by the server. It never comes back: to change it is to paste another. */
export function ConnectAccountDialog({ ways: kept, onClose, onConnected }: {
  /** The ways of the account there is, when its key is being changed. */
  ways: PaymentWays | null; onClose: () => void; onConnected: (account: PaymentAccount) => void;
}) {
  const [apiKey, setApiKey] = useState('');
  const [ways, setWays] = useState(kept ?? everyWay);
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();
  const ready = apiKey.trim() && password.trim() && hasAnyWay(ways);

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (ready) void send(() => connectPaymentAccount({ ...ways, apiKey, password }), onConnected);
  };

  return <Dialog busy={busy} description="A chave fica cifrada no servidor e não aparece de novo nesta tela." onClose={onClose} size="md"
    title={kept ? 'Trocar a chave do Asaas' : 'Conectar o Asaas'}>
    <form className="grid gap-5" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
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

/** What the site offers to the buyer. The charges already made can still be paid, whatever changes here. */
export function ChangeWaysDialog({ ways: kept, onClose, onChanged }: { ways: PaymentWays; onClose: () => void; onChanged: (account: PaymentAccount) => void }) {
  const [ways, setWays] = useState(kept);
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password && hasAnyWay(ways)) void send(() => setPaymentWays({ ...ways, password }), onChanged);
  };

  return <Dialog busy={busy} description="Vale para as próximas compras. O que já foi cobrado continua podendo ser pago." onClose={onClose} size="md" title="Formas de pagamento">
    <form className="grid gap-5" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
      <PaymentWaysFields onChange={setWays} ways={ways} />
      <PasswordField onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !password || !hasAnyWay(ways)} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

/** The site stops charging, and what was already paid stays as it is. */
export function DisconnectAccountDialog({ onClose, onDisconnected }: { onClose: () => void; onDisconnected: (account: PaymentAccount) => void }) {
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password) void send(() => disconnectPaymentAccount(password), onDisconnected);
  };

  return <Dialog busy={busy} description="O site deixa de cobrar e volta a vender por orçamento e pelo WhatsApp. Um Pix ou boleto já gerado ainda pode ser pago, mas o sistema deixa de saber: para isso, conecte a mesma conta de novo."
    onClose={onClose} size="sm" title="Desconectar o Asaas?">
    <form className="grid gap-4" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
      <PasswordField autoFocused onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !password} type="submit" variant="danger">{busy ? 'Desconectando...' : 'Desconectar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

function PasswordField({ value, onChange, autoFocused }: { value: string; onChange: (value: string) => void; autoFocused?: boolean }) {
  return (
    <Field hint="A senha com que você entra na operação, para confirmar." htmlFor="payment-password" label="Sua senha">
      <Input autoComplete="current-password" data-autofocus={autoFocused} id="payment-password" onChange={event => onChange(event.target.value)} type="password" value={value} />
    </Field>
  );
}

function Refusal({ children }: { children: string }) {
  return children ? <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{children}</p> : null;
}

/** One change at a time: what was refused is said in the dialog, which stays open with what was typed. */
function useSending<Account>() {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const send = async (work: () => Promise<Account>, done: (account: Account) => void) => {
    setBusy(true); setError('');
    try {
      done(await work());
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  };
  return { busy, error, send };
}
