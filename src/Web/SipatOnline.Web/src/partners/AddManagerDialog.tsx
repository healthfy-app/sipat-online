import { useState, type FormEvent } from 'react';
import { blankAccount, NewAccountFields } from '@/components/NewAccountFields';
import { Dialog } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { addPartnerManager, type PartnerOverview } from './api';
import { FormDialogActions } from '@/components/ui/form-dialog-actions';

/** One more manager of a partner: they sign in on the partner's address. */
export default function AddManagerDialog({ partner, onClose, onAdded }: { partner: PartnerOverview; onClose: () => void; onAdded: (name: string) => Promise<void> }) {
  const [account, setAccount] = useState(blankAccount);
  const { busy, error, send } = useSending();

  function save(event: FormEvent) {
    event.preventDefault();
    const name = account.name.trim();
    void send(async () => {
      await addPartnerManager(partner.id, { name, login: account.login.trim(), password: account.password });
      await onAdded(name);
    });
  }

  return (
    <Dialog busy={busy} description={`Quem entra no painel da ${partner.name} e nas empresas dela.`} onClose={onClose} title="Adicionar gestor">
      <form className="grid gap-4" onSubmit={save}>
        <ErrorNote>{error}</ErrorNote>
        <NewAccountFields account={account} id="manager" onChange={setAccount} />
        <FormDialogActions action="Adicionar gestor" busy={busy} busyAction="Adicionando..." onCancel={onClose} />
      </form>
    </Dialog>
  );
}
