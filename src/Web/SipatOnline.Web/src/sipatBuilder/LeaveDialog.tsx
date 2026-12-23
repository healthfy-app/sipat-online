import { Save } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';

/** Asked when leaving the board with something not saved, or saved and not with the participants yet. */
export default function LeaveDialog({ dirty, published, busy, onStay, onDiscard, onSave }: {
  dirty: boolean; published: boolean; busy: boolean; onStay: () => void; onDiscard: () => void; onSave: () => void;
}) {
  return (
    <Dialog description={dirty ? `As alterações deste treinamento ainda não foram salvas${published ? ' nem chegaram aos participantes' : ''}. Se sair agora, elas se perdem.`
      : 'As alterações estão salvas, mas ainda não chegaram aos participantes.'} onClose={onStay} title={dirty ? 'Sair sem salvar?' : 'Sair sem atualizar os participantes?'}>
      <DialogActions>
        <Button onClick={onStay} variant="outline">Continuar editando</Button>
        <Button onClick={onDiscard} variant="destructive">{dirty ? 'Sair sem salvar' : 'Sair sem atualizar'}</Button>
        <Button disabled={busy} onClick={onSave}><Save /> {!published ? 'Salvar e sair' : dirty ? 'Salvar, atualizar e sair' : 'Atualizar e sair'}</Button>
      </DialogActions>
    </Dialog>
  );
}
