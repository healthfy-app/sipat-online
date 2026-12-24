import { useState, type FormEvent } from 'react';
import { deleteUsers, type DeletedUsers } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { pluralize } from '@/courseEditor/courseFormat';
import { useSending } from '@/lib/useSending';
import { named, type AccountDialogProps } from './accountDialog';
import { LeftOutList } from './LeftOutList';

/** Takes people out: they lose the access and leave the list, and nothing is erased. Who cannot be is listed with the reason. */
export function DeleteAccountsDialog({ people, onClose, onDone }: AccountDialogProps) {
  const { busy, error, send } = useSending();
  const [result, setResult] = useState<DeletedUsers | null>(null);
  const done = (outcome: DeletedUsers) => onDone(outcome.deleted === 0 ? ''
    : people.length === 1 && people[0].displayName ? `A conta de ${people[0].displayName} foi excluída.`
      : `${pluralize(outcome.deleted, 'pessoa excluída', 'pessoas excluídas')}.`);

  function remove(event: FormEvent) {
    event.preventDefault();
    void send(async () => {
      const outcome = await deleteUsers(people.map(person => person.id));
      if (outcome.kept.length === 0) done(outcome);
      else setResult(outcome);
    });
  }

  if (result) {
    return <Dialog description={result.deleted > 0 ? `${pluralize(result.deleted, 'pessoa excluída', 'pessoas excluídas')}. Estas não puderam ser:` : 'Veja o motivo:'}
      onClose={() => done(result)} title={result.deleted > 0 ? 'Nem todos foram excluídos' : 'Não foi possível excluir'}>
      <LeftOutList onClose={() => done(result)} people={result.kept} />
    </Dialog>;
  }

  return <Dialog busy={busy} description={named(people, 'pessoa', 'pessoas')} onClose={onClose} title="Excluir">
    <form className="grid gap-4" onSubmit={remove}>
      <ErrorNote>{error}</ErrorNote>
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Perde o acesso e sai da lista, e a vaga fica livre. Se coordena uma unidade, deixa de coordenar.</li>
        <li>O andamento e os certificados ficam guardados.</li>
        <li>Se precisar, dá para reativar: o cadastro fica entre os inativos.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button data-autofocus disabled={busy} type="submit" variant="danger">{busy ? 'Excluindo...' : 'Excluir'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
