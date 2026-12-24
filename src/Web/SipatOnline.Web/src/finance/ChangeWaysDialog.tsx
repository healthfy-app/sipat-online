import { useState, type FormEvent } from 'react';
import { setPaymentWays, type PaymentAccount, type PaymentWays } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { PasswordField } from './PasswordField';
import { hasAnyWay, PaymentWaysFields } from './PaymentWaysFields';
import { useSending } from '@/lib/useSending';

/** What the site offers to the buyer. The charges already made can still be paid, whatever changes here. */
export function ChangeWaysDialog({ ways: kept, onClose, onChanged }: { ways: PaymentWays; onClose: () => void; onChanged: (account: PaymentAccount) => void }) {
  const [ways, setWays] = useState(kept);
  const [password, setPassword] = useState('');
  const { busy, error, send } = useSending();

  const save = (event: FormEvent) => {
    event.preventDefault();
    if (password && hasAnyWay(ways)) void send(async () => onChanged(await setPaymentWays({ ...ways, password })));
  };

  return <Dialog busy={busy} description="Vale para as próximas compras. O que já foi cobrado continua podendo ser pago." onClose={onClose} size="md" title="Formas de pagamento">
    <form className="grid gap-5" noValidate onSubmit={save}>
      <ErrorNote>{error}</ErrorNote>
      <PaymentWaysFields onChange={setWays} ways={ways} />
      <PasswordField onChange={setPassword} value={password} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy || !password || !hasAnyWay(ways)} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
