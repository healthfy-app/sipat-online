import { useState } from 'react';
import { promoteToAdministrator } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { pluralize } from '@/courseEditor/courseFormat';
import { getErrorMessage } from '@/lib/errorMessage';
import { named, type AccountDialogProps, type AccountTarget } from './accountDialog';

/** A collaborator (or several) starts administrating the company, with the account they already have. */
export function PromoteDialog({ people, onClose, onDone }: AccountDialogProps) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [left, setLeft] = useState(people);
  const changed = people.length - left.length;
  const message = (count: number) => `${(people.length === 1 && people[0].displayName) || pluralize(count, 'pessoa', 'pessoas')} agora ${count === 1 ? 'administra' : 'administram'} a empresa. Com a plataforma já aberta, a gestão aparece em até 5 minutos, ao atualizar a página.`;
  const close = () => (changed > 0 ? onDone(message(changed)) : onClose());

  async function promote() {
    setBusy(true); setError('');
    const failed: AccountTarget[] = [];
    let reason = '';
    for (const person of left) {
      try { await promoteToAdministrator(person.id); } catch (failure) { failed.push(person); reason = getErrorMessage(failure); }
    }
    setBusy(false);
    if (failed.length === 0) {
      onDone(message(people.length));
      return;
    }
    setLeft(failed);
    setError(people.length === 1 ? reason : `Não foi possível com ${failed.map(person => person.displayName ?? 'alguém de outra página').join(', ')}. ${reason}`);
  }

  return <Dialog busy={busy} description={named(people, 'colaborador', 'colaboradores')} onClose={close} title="Tornar administrador">
    <div className="grid gap-4">
      <ErrorNote>{error}</ErrorNote>
      <ul className="m-0 grid gap-1.5 pl-5 text-sm">
        <li>Passa a cuidar da empresa: colaboradores, treinamentos e certificados.</li>
        <li>Continua com o mesmo login, a mesma senha e o mesmo andamento, e ainda faz os treinamentos.</li>
        <li>Continua na lista de colaboradores e no limite de acessos. Se coordenava uma unidade, deixa de coordenar: passa a alcançar todas.</li>
      </ul>
      <DialogActions>
        <Button disabled={busy} onClick={close} variant="outline">{changed > 0 ? 'Fechar' : 'Cancelar'}</Button>
        <Button data-autofocus disabled={busy} onClick={() => void promote()}>{busy ? 'Salvando...' : error ? 'Tentar de novo' : 'Tornar administrador'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
