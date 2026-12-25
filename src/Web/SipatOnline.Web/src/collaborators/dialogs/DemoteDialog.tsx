import { removeAdministrator } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import type { AccountDialogProps, AccountTarget } from './accountDialog';

/** An administrator goes back to being a collaborator. */
export function DemoteDialog({ person, onClose, onDone }: { person: AccountTarget } & Omit<AccountDialogProps, 'people'>) {
  const { busy, error, send } = useSending();

  const demote = () => send(async () => {
    await removeAdministrator(person.id);
    onDone(`${person.displayName ?? 'A pessoa'} não administra mais a empresa.`);
  });

  return <Dialog busy={busy} description={person.displayName && <span data-no-translate>{person.displayName}</span>} onClose={onClose} title="Remover da administração">
    <div className="grid gap-4">
      <ErrorNote>{error}</ErrorNote>
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Deixa de ver a gestão da empresa e continua como colaborador. Pode passar a coordenar uma unidade.</li>
        <li>Continua com o mesmo login, a mesma senha e o mesmo andamento.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button data-autofocus disabled={busy} onClick={() => void demote()}>{busy ? 'Salvando...' : 'Remover da administração'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
