import { Ban } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';

export default function EndTrainingDialog({ title, onClose, onEnd }: { title: string; onClose: () => void; onEnd: () => void }) {
  return (
    <Dialog description="Ele deixa de aparecer para os participantes e fica bloqueado para edição. Dá para reativá-lo depois na lista de treinamentos."
      onClose={onClose} title={`Encerrar "${title}"?`}>
      <DialogActions>
        <Button onClick={onClose} variant="outline">Voltar</Button>
        <Button onClick={onEnd} variant="destructive"><Ban /> Encerrar treinamento</Button>
      </DialogActions>
    </Dialog>
  );
}
