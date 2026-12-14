import { useState, type FormEvent } from 'react';
import { turnCardOff, turnCardOn, type CardTerms, type PaymentAccount } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { cnpjText } from './format';
import { PasswordField, Refusal, useSending } from './PaymentAccountDialogs';

/** The most PicPay splits a purchase in, and what the site begins with. */
const mostInstallments = 12;
const firstInstallments = 3;

/** What lets the buyer's browser hand the card to PicPay. The token is not a secret, but it is only shown by its end: to change the terms is to paste it again. */
export function TurnCardOnDialog({ card, onClose, onDone }: { card: CardTerms | null; onClose: () => void; onDone: (account: PaymentAccount) => void }) {
  const [merchant, setMerchant] = useState(card ? cnpjText(card.merchant) : '');
  const [token, setToken] = useState('');
  const [installments, setInstallments] = useState(card?.installments ?? firstInstallments);
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();
  const ready = [merchant, token, password].every(value => value.trim());

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (ready) void send(() => turnCardOn({ merchant, token, installments, password }), onDone);
  };

  return <Dialog busy={busy} description="O comprador digita o cartão no site e o navegador dele entrega os dados direto ao PicPay. O número não passa pelo nosso servidor."
    onClose={onClose} size="md" title={card ? 'Alterar o cartão de crédito' : 'Ligar o cartão de crédito'}>
    <form className="grid gap-4" noValidate onSubmit={save}>
      <Refusal>{error}</Refusal>
      <Field hint="O CNPJ da conta que recebe, como está no PicPay." htmlFor="card-merchant" label="CNPJ da conta no PicPay">
        <Input autoComplete="off" data-autofocus id="card-merchant" onChange={event => setMerchant(event.target.value)} placeholder="00.000.000/0000-00" spellCheck={false} value={merchant} />
      </Field>
      <Field hint={card ? `O atual termina em ${card.tokenEnd}. Cole de novo para salvar.` : 'O PicPay fornece este token (transparentToken) junto com a liberação do Checkout E-commerce.'}
        htmlFor="card-token" label="Token do checkout transparente">
        <Input autoComplete="off" id="card-token" onChange={event => setToken(event.target.value)} spellCheck={false} value={token} />
      </Field>
      <Field hint="Sem juros para o comprador." htmlFor="card-installments" label="Parcelar em até">
        <NativeSelect id="card-installments" onChange={event => setInstallments(Number(event.target.value))} value={installments}>
          {Array.from({ length: mostInstallments }, (_, index) => index + 1).map(count => <option key={count} value={count}>{count === 1 ? 'Só à vista' : `${count}x`}</option>)}
        </NativeSelect>
      </Field>
      <PasswordField onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !ready} type="submit">{busy ? 'Salvando...' : card ? 'Salvar' : 'Ligar o cartão'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

/** The site stops offering the card; what was already paid stays as it is. */
export function TurnCardOffDialog({ onClose, onDone }: { onClose: () => void; onDone: (account: PaymentAccount) => void }) {
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending<PaymentAccount>();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password) void send(() => turnCardOff(password), onDone);
  };

  return <Dialog busy={busy} description="O site deixa de oferecer o cartão. Quem já escolheu o cartão e ainda não pagou paga com Pix na página do pedido. O que já foi pago não muda."
    onClose={onClose} size="sm" title="Desligar o cartão de crédito?">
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
