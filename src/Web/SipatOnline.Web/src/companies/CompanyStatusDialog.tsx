import { useState } from 'react';
import { changeCompanyStatus, type PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { getErrorMessage } from '@/lib/errorMessage';

/** Turns a company off or back on, after saying what that does. Nothing is erased either way. */
export default function CompanyStatusDialog({ company, onChanged, onClose }: {
  company: PlatformCompanyOverview;
  onChanged: (message: string) => void;
  onClose: () => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function confirm() {
    const activate = !company.isActive;
    setBusy(true); setError('');
    try {
      await changeCompanyStatus(company.id, activate);
      onChanged(activate
        ? `${company.name} foi reativada. O endereço volta a abrir em até 10 minutos.`
        : `${company.name} foi inativada. O portal dela não abre mais.`);
    } catch (failure) {
      setError(getErrorMessage(failure, 'Não foi possível alterar a empresa.'));
      setBusy(false);
    }
  }

  return (
    <Dialog
      description={company.isActive
        ? 'A empresa continua cadastrada, com participantes, treinamentos, progresso e certificados guardados.'
        : 'A empresa volta a funcionar como antes, com tudo o que tinha.'}
      onClose={() => { if (!busy) onClose(); }}
      title={company.isActive ? `Inativar ${company.name}?` : `Reativar ${company.name}?`}
    >
      <div className="grid gap-4">
        {company.isActive
          ? <ul className="m-0 grid list-disc gap-1.5 pl-5 text-sm text-muted-foreground">
            <li>O portal da empresa para de abrir na hora, para participantes e administradores.</li>
            <li>Ninguém entra, assiste ou emite certificado enquanto ela estiver inativa.</li>
            <li>Nada é apagado: reativar devolve tudo.</li>
          </ul>
          : <ul className="m-0 grid list-disc gap-1.5 pl-5 text-sm text-muted-foreground">
            <li>O portal volta a abrir para participantes e administradores.</li>
            <li>O endereço seguro (HTTPS) pode levar até 10 minutos para voltar.</li>
          </ul>}
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
        <div className="flex flex-wrap justify-end gap-2">
          <Button disabled={busy} onClick={() => onClose()} variant="outline">Cancelar</Button>
          <Button disabled={busy} onClick={() => void confirm()} variant={company.isActive ? 'destructive' : 'default'}>
            {busy ? 'Salvando...' : company.isActive ? 'Inativar empresa' : 'Reativar empresa'}
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
