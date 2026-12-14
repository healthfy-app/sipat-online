import { useState, type FormEvent } from 'react';
import { connectPaymentAccount, disconnectPaymentAccount, type PaymentAccount } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';

/** The credentials, as PicPay's panel gives them. They go to the server and never come back: to change one is to type the three again. */
export function ConnectAccountDialog({ replacing, onClose, onConnected }: {
  replacing: boolean; onClose: () => void; onConnected: (account: PaymentAccount) => void;
}) {
  const [test, setTest] = useState(false);
  const [clientId, setClientId] = useState('');
  const [clientSecret, setClientSecret] = useState('');
  const [noticeToken, setNoticeToken] = useState('');
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();
  const ready = [clientId, clientSecret, noticeToken, password].every(value => value.trim());

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (ready) void send(() => connectPaymentAccount({ clientId, clientSecret, noticeToken, test, password }), onConnected);
  };

  return <Dialog busy={busy} description="As credenciais ficam cifradas no servidor e não aparecem de novo nesta tela." onClose={onClose} size="md"
    title={replacing ? 'Trocar as credenciais do PicPay' : 'Conectar o PicPay'}>
    <form className="grid gap-4" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
      <Field hint="No de teste, nenhum dinheiro é movimentado." htmlFor="payment-environment" label="Ambiente">
        <NativeSelect data-autofocus id="payment-environment" onChange={event => setTest(event.target.value === 'test')} value={test ? 'test' : 'production'}>
          <option value="production">Produção</option>
          <option value="test">Teste</option>
        </NativeSelect>
      </Field>
      <Field htmlFor="payment-client-id" label="client_id">
        <Input autoComplete="off" id="payment-client-id" onChange={event => setClientId(event.target.value)} spellCheck={false} value={clientId} />
      </Field>
      <Field htmlFor="payment-client-secret" label="client_secret">
        <Input autoComplete="new-password" id="payment-client-secret" onChange={event => setClientSecret(event.target.value)} type="password" value={clientSecret} />
      </Field>
      <Field hint="O que o painel do PicPay mostra junto do endereço de notificação." htmlFor="payment-notice-token" label="Token de notificação">
        <Input autoComplete="new-password" id="payment-notice-token" onChange={event => setNoticeToken(event.target.value)} type="password" value={noticeToken} />
      </Field>
      <PasswordField onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !ready} type="submit">{busy ? 'Conferindo com o PicPay...' : 'Conectar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

/** The site stops charging by Pix and card, and what was already paid stays as it is. With the boletos on, it goes on with them. */
export function DisconnectAccountDialog({ keepsBoleto, onClose, onDisconnected }: { keepsBoleto: boolean; onClose: () => void; onDisconnected: (account: PaymentAccount) => void }) {
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password) void send(() => disconnectPaymentAccount(password), onDisconnected);
  };

  return <Dialog busy={busy} description={`${keepsBoleto ? 'O site deixa de cobrar por Pix e cartão e segue só com o boleto.' : 'O site deixa de cobrar e volta a vender por orçamento e pelo WhatsApp.'} Um Pix já gerado que for pago depois disso só é reconhecido se a mesma conta for conectada de novo em até 2 dias.`}
    onClose={onClose} size="sm" title="Desconectar o PicPay?">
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

export function PasswordField({ value, onChange, autoFocused }: { value: string; onChange: (value: string) => void; autoFocused?: boolean }) {
  return (
    <Field hint="A senha com que você entra na operação, para confirmar." htmlFor="payment-password" label="Sua senha">
      <Input autoComplete="current-password" data-autofocus={autoFocused} id="payment-password" onChange={event => onChange(event.target.value)} type="password" value={value} />
    </Field>
  );
}

export function Refusal({ children }: { children: string }) {
  return children ? <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{children}</p> : null;
}

/** One change at a time: what was refused is said in the dialog, which stays open with what was typed. */
export function useSending<Account>() {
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
