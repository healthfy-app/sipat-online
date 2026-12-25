import { TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { PaymentAccount } from '@/api';
import { EmptyState } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { DoneNote } from '@/components/ui/note';
import { AsaasCard } from './AsaasCard';
import { ChangeWaysDialog } from './ChangeWaysDialog';
import { ConnectAccountDialog } from './ConnectAccountDialog';
import { DisconnectAccountDialog } from './DisconnectAccountDialog';
import { PaymentWaysCard } from './PaymentWaysCard';
import { useAccountStanding } from './useAccountStanding';

/**
 * The Asaas account that receives what the site sells: connected with one key, and from then on a list of what is right
 * and of what is missing. Asaas is asked as soon as the tab opens.
 */
export function PaymentAccountTab({ account, error, onChange }: { account: PaymentAccount | null; error: string; onChange: (account: PaymentAccount) => void }) {
  const [notice, setNotice] = useState('');
  const [open, setOpen] = useState<'connect' | 'ways' | 'disconnect' | null>(null);
  const connected = account?.connected ?? false;
  const { standing, asking, problem, check, settle } = useAccountStanding(connected, onChange);

  if (error) return <EmptyState title={error} />;
  if (!account) return <LoadingState>Carregando a conta de pagamento...</LoadingState>;

  const changed = (message: string) => (next: PaymentAccount) => {
    settle(next);
    onChange(next); setNotice(message); setOpen(null);
  };

  return (
    <div className="grid max-w-3xl gap-4">
      <DoneNote>{notice}</DoneNote>
      {!account.canKeep && (
        <p className="m-0 flex items-start gap-2.5 rounded-md bg-warning-soft px-3 py-2.5 text-sm text-warning">
          <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
          <span>Este servidor ainda não tem a chave que protege as credenciais (PAYMENT_VAULT_KEY). Ela é configurada no deploy; até lá, não dá para conectar a conta.</span>
        </p>
      )}
      <AsaasCard account={account} asking={asking} onCheck={() => void check()} onOpen={setOpen} problem={problem} standing={standing} />
      {account.ways && <PaymentWaysCard onEdit={() => setOpen('ways')} ways={account.ways}>
        {account.ways.boleto && <>Quem escolhe o boleto cria a senha sem esperar o banco, e você libera a entrada em <Link className="font-medium text-primary underline-offset-2 hover:underline" to="/platform/pendentes">Pendentes</Link>.</>}
      </PaymentWaysCard>}
      {open === 'connect' && <ConnectAccountDialog onClose={() => setOpen(null)} onConnected={changed(connected ? 'Chave trocada.' : 'Conta conectada. O site já pode cobrar.')} ways={account.ways} />}
      {open === 'ways' && account.ways && <ChangeWaysDialog onChanged={changed('Formas de pagamento salvas. O site já mostra assim.')} onClose={() => setOpen(null)} ways={account.ways} />}
      {open === 'disconnect' && <DisconnectAccountDialog onClose={() => setOpen(null)} onDisconnected={changed('Conta desconectada. O site parou de cobrar.')} />}
    </div>
  );
}
