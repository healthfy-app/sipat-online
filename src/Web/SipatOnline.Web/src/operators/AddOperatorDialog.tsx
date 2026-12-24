import { useState, type FormEvent } from 'react';
import { createPlatformOperator, type PlatformOperator } from '@/api';
import { blankAccount, NewAccountFields } from '@/components/NewAccountFields';
import { Dialog } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { FormDialogActions } from '@/components/ui/form-dialog-actions';

/** Gives someone the whole platform: login, name and first password. */
export default function AddOperatorDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (operator: PlatformOperator) => void }) {
  const [account, setAccount] = useState(blankAccount);
  const { busy, error, send } = useSending();

  function save(event: FormEvent) {
    event.preventDefault();
    void send(async () => onCreated(await createPlatformOperator({
      displayName: account.name.trim(), loginIdentifier: account.login.trim(), initialPassword: account.password,
    })));
  }

  return (
    <Dialog busy={busy} description="Quem tem este acesso vê e altera todas as empresas da plataforma." onClose={onClose} title="Novo superusuário">
      <form className="grid gap-4" onSubmit={save}>
        <ErrorNote>{error}</ErrorNote>
        <NewAccountFields account={account} id="operator" loginHint="Use nome.sobrenome, sem acento." onChange={setAccount} passwordLabel="Senha" />
        <FormDialogActions action="Criar superusuário" busy={busy} busyAction="Criando..." onCancel={onClose} />
      </form>
    </Dialog>
  );
}
