import { useState, type FormEvent } from 'react';
import { disconnectPaymentAccount, type PaymentAccount } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { PasswordField } from './PasswordField';
import { useSending } from '@/lib/useSending';

/** The site stops charging, and what was already paid stays as it is. */
export function DisconnectAccountDialog({ onClose, onDisconnected }: { onClose: () => void; onDisconnected: (account: PaymentAccount) => void }) {
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password) void send(async () => onDisconnected(await disconnectPaymentAccount(password)));
  };

  return <Dialog busy={busy} description="O site deixa de cobrar e volta a vender por orçamento e pelo WhatsApp. Um Pix ou boleto já gerado ainda pode ser pago, mas o sistema deixa de saber: para isso, conecte a mesma conta de novo."
    onClose={onClose} size="sm" title="Desconectar o Asaas?">
    <form className="grid gap-4" noValidate onSubmit={save}>
      <ErrorNote>{error}</ErrorNote>
      <PasswordField autoFocused onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !password} type="submit" variant="danger">{busy ? 'Desconectando...' : 'Desconectar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
