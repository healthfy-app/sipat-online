import { useState, type FormEvent } from 'react';
import { createPlatformUser, type PlatformUserSummary } from '@/api';
import { blankAccount, NewAccountFields } from '@/components/NewAccountFields';
import { Dialog } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { FormDialogActions } from '@/components/ui/form-dialog-actions';

/** Cria um administrador para a empresa, sem sair da tela onde a pessoa está. */
export default function AddAdministratorDialog({ companyId, companyName, onClose, onCreated }: {
  companyId: string; companyName: string; onClose: () => void; onCreated: (administrator: PlatformUserSummary) => Promise<void>;
}) {
  const [account, setAccount] = useState(blankAccount);
  const { busy, error, send } = useSending();

  function save(event: FormEvent) {
    event.preventDefault();
    void send(async () => onCreated(await createPlatformUser({
      tenantId: companyId, displayName: account.name.trim(), loginIdentifier: account.login.trim(), initialPassword: account.password, role: 'ClientAdmin',
    })));
  }

  return (
    <Dialog busy={busy} description={`Quem vai administrar os treinamentos da ${companyName}.`} onClose={onClose} title="Adicionar administrador">
      <form className="grid gap-4" onSubmit={save}>
        <ErrorNote>{error}</ErrorNote>
        <NewAccountFields account={account} id="admin" onChange={setAccount} passwordLabel="Senha inicial temporária" />
        <FormDialogActions action="Adicionar administrador" busy={busy} busyAction="Adicionando..." onCancel={onClose} />
      </form>
    </Dialog>
  );
}
