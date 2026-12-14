import { useState, type FormEvent } from 'react';
import { turnBoletoOff, turnBoletoOn, type BoletoAccount } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { plural } from './format';
import { PasswordField, Refusal, useSending } from './PaymentAccountDialogs';

/** The most days the server lets a boleto have to fall due, and what the site begins with. */
const mostDays = 30;
const firstDays = 5;

/** The credentials, as PicPay's panel gives them, and the days to fall due. With the boletos already on, the days change without typing the credentials again. */
export function TurnBoletoOnDialog({ account, onClose, onDone }: { account: BoletoAccount; onClose: () => void; onDone: (account: BoletoAccount) => void }) {
  const isOn = account.connected;
  const [clientId, setClientId] = useState('');
  const [clientSecret, setClientSecret] = useState('');
  const [dueInDays, setDueInDays] = useState(account.dueInDays ?? firstDays);
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<BoletoAccount>();
  const typed = [clientId, clientSecret].filter(value => value.trim()).length;
  const ready = password.trim() !== '' && (typed === 2 || (isOn && typed === 0));

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (ready) void send(() => turnBoletoOn({ clientId, clientSecret, dueInDays, password }), onDone);
  };

  return <Dialog busy={busy} description="O PicPay não tem ambiente de teste para boletos: todo boleto emitido é de verdade, com o seu CNPJ. As credenciais ficam cifradas no servidor e não aparecem de novo aqui."
    onClose={onClose} size="md" title={isOn ? 'Alterar o boleto' : 'Ligar o boleto'}>
    <form className="grid gap-4" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
      <Field hint={isOn ? `O atual termina em ${account.clientIdEnd}. Deixe os dois em branco para manter a conta.` : 'No painel do PicPay, em Integrações, na aba Boletos. Não são as mesmas do Checkout.'} htmlFor="boleto-client-id" label="client_id">
        <Input autoComplete="off" data-autofocus={!isOn || undefined} id="boleto-client-id" onChange={event => setClientId(event.target.value)} spellCheck={false} value={clientId} />
      </Field>
      <Field htmlFor="boleto-client-secret" label="client_secret">
        <Input autoComplete="new-password" id="boleto-client-secret" onChange={event => setClientSecret(event.target.value)} type="password" value={clientSecret} />
      </Field>
      <Field hint="Se cair no fim de semana, vence na segunda-feira. O banco ainda aceita por 30 dias depois, pelo mesmo valor." htmlFor="boleto-days" label="Vencimento">
        <NativeSelect data-autofocus={isOn || undefined} id="boleto-days" onChange={event => setDueInDays(Number(event.target.value))} value={dueInDays}>
          {Array.from({ length: mostDays }, (_, index) => index + 1).map(days => <option key={days} value={days}>{plural(days, 'dia', 'dias')} depois da compra</option>)}
        </NativeSelect>
      </Field>
      <PasswordField onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !ready} type="submit">{busy ? 'Conferindo com o PicPay...' : isOn ? 'Salvar' : 'Ligar o boleto'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

/** The site stops offering the boletos. The ones already issued can still be paid, and nobody asks PicPay about them any more. */
export function TurnBoletoOffDialog({ isOnlyWay, onClose, onDone }: { isOnlyWay: boolean; onClose: () => void; onDone: (account: BoletoAccount) => void }) {
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<BoletoAccount>();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password) void send(() => turnBoletoOff(password), onDone);
  };

  return <Dialog busy={busy} description={`Os boletos já emitidos ainda podem ser pagos no banco, mas o sistema deixa de perguntar ao PicPay por eles: marque em Pendentes os que forem pagos.${isOnlyWay ? ' Sem o boleto, o site volta a vender por orçamento e pelo WhatsApp.' : ''}`}
    onClose={onClose} size="sm" title="Desligar o boleto?">
    <form className="grid gap-4" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
      <PasswordField autoFocused onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !password} type="submit" variant="danger">{busy ? 'Desligando...' : 'Desligar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
