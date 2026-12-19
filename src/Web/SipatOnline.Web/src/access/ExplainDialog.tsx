import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { useLeaving } from '@/lib/leaving';
import { dayLabel } from './dates';
import { startRenewal } from './renew';

export type Shut = 'closed' | 'ended';

/** What a gray lock says when it is clicked: why it is there, and for an ended SIPAT the way to start another. */
export default function ExplainDialog({ about, company, accessUntil, canRenew, onClose }: {
  about: Shut; company: string; accessUntil: string | null; canRenew: boolean; onClose: () => void;
}) {
  const [busy, setBusy] = useLeaving();
  const [error, setError] = useState('');
  const renew = async () => {
    setBusy(true); setError('');
    try { await startRenewal(); } catch (failure) { setError(getErrorMessage(failure)); setBusy(false); }
  };
  return <Dialog onClose={onClose} title={about === 'closed' ? 'SIPAT encerrada' : 'Treinamento encerrado'}>
    {about === 'closed'
      ? <p className="m-0 text-sm leading-relaxed">
        {accessUntil ? `A SIPAT da ${company} terminou em ${dayLabel(accessUntil)}.` : `A SIPAT da ${company} terminou.`} Os relatórios e certificados continuam aqui, mas nada mais pode ser mudado.
      </p>
      : <p className="m-0 text-sm leading-relaxed">Este treinamento já terminou e fica guardado como estava. Para usar de novo, faça uma cópia dele com Duplicar.</p>}
    {error && <p className="mt-3 mb-0 text-sm font-medium text-destructive" role="alert">{error}</p>}
    <DialogActions className="mt-4">
      <Button onClick={onClose} variant="outline">Fechar</Button>
      {about === 'closed' && canRenew && <Button disabled={busy} onClick={() => void renew()}>Fazer outra SIPAT</Button>}
    </DialogActions>
  </Dialog>;
}
