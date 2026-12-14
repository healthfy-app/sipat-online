import { TriangleAlert } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { checkPaymentAccount, type PaymentAccount, type PaymentStanding } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { EmptyState } from '@/components/ui/page';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { AccountHealth } from './AccountHealth';
import { Facts } from './Facts';
import { when } from './format';
import { ChangeWaysDialog, ConnectAccountDialog, DisconnectAccountDialog } from './PaymentAccountDialogs';
import { PaymentWaysCard } from './PaymentWaysCard';

const moment = (at: string | null) => (at ? when.format(new Date(at)) : null);

/**
 * The Asaas account that receives what the site sells: connected with one key, and from then on a list of what is right
 * and of what is missing. Asaas is asked as soon as the tab opens.
 */
export function PaymentAccountTab({ account, error, onChange }: { account: PaymentAccount | null; error: string; onChange: (account: PaymentAccount) => void }) {
  const [notice, setNotice] = useState('');
  const [open, setOpen] = useState<'connect' | 'ways' | 'disconnect' | null>(null);
  // the account is read again without it by whoever did not ask Asaas
  const [standing, setStanding] = useState<PaymentStanding | null>(null);
  const [asking, setAsking] = useState(false);
  const [problem, setProblem] = useState('');
  const asked = useRef(false);
  const connected = account?.connected ?? false;

  const check = useCallback(async () => {
    setAsking(true); setProblem('');
    try {
      const next = await checkPaymentAccount();
      setStanding(next.standing);
      onChange(next);
    } catch (failure) {
      setProblem(getErrorMessage(failure));
    } finally {
      setAsking(false);
    }
  }, [onChange]);

  useEffect(() => {
    if (!connected || asked.current) return;
    asked.current = true;
    void check();
  }, [connected, check]);

  if (error) return <EmptyState title={error} />;
  if (!account) return <LoadingState>Carregando a conta de pagamento...</LoadingState>;

  const changed = (message: string) => (next: PaymentAccount) => {
    // what was just asked while connecting is not asked again
    asked.current = true;
    if (next.standing || !next.connected) setStanding(next.standing);
    onChange(next); setNotice(message); setOpen(null);
  };

  return (
    <div className="grid max-w-3xl gap-4">
      {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
      {!account.canKeep && (
        <p className="m-0 flex items-start gap-2.5 rounded-md bg-warning-soft px-3 py-2.5 text-sm text-warning">
          <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
          <span>Este servidor ainda não tem a chave que protege as credenciais (PAYMENT_VAULT_KEY). Ela é configurada no deploy; até lá, não dá para conectar a conta.</span>
        </p>
      )}
      <Card>
        <CardHeader>
          <div className="flex flex-wrap items-center gap-2.5">
            <CardTitle as="h2">Asaas</CardTitle>
            <Badge variant={!connected ? 'neutral' : account.failing ? 'destructive' : 'success'}>{!connected ? 'Não conectado' : account.failing ? 'Com falha' : 'Conectado'}</Badge>
            {connected && account.test && <Badge variant="warning">Ambiente de teste</Badge>}
          </div>
          <CardDescription>
            {!connected ? 'Conecte a sua conta do Asaas para o site receber por Pix, cartão e boleto. Você só precisa de uma chave.'
              : account.test ? 'Esta chave é do ambiente de teste do Asaas: nenhum dinheiro é movimentado.'
                : 'O que o site vende cai nesta conta.'}
          </CardDescription>
        </CardHeader>
        <CardContent className="grid gap-5">
          {connected && <>
            <AccountHealth account={account} asking={asking} standing={standing} />
            <Facts>
              <dt className="text-muted-foreground">Chave</dt>
              <dd className="m-0 font-medium">termina em {account.keyEnd}, desde {moment(account.connectedAt)}</dd>
              <dt className="text-muted-foreground">Última cobrança feita</dt>
              <dd className="m-0 font-medium tabular-nums">{moment(account.chargedAt) ?? 'Nenhuma ainda'}</dd>
              <dt className="text-muted-foreground">Último aviso de pagamento</dt>
              <dd className="m-0 font-medium tabular-nums">{moment(account.noticeAt) ?? 'Nenhum ainda. O primeiro chega com a primeira venda paga.'}</dd>
            </Facts>
          </>}
          {problem && <p className="m-0 text-sm font-medium text-destructive" role="alert">{problem}</p>}
          <div className="flex flex-wrap gap-2">
            {connected && <Button disabled={asking} onClick={() => void check()}>{asking ? 'Testando...' : 'Testar a conexão'}</Button>}
            <Button disabled={!account.canKeep} onClick={() => setOpen('connect')} variant={connected ? 'outline' : 'default'}>{connected ? 'Trocar a chave' : 'Conectar o Asaas'}</Button>
            {connected && <Button onClick={() => setOpen('disconnect')} variant="danger">Desconectar</Button>}
          </div>
        </CardContent>
      </Card>
      {account.ways && <PaymentWaysCard onEdit={() => setOpen('ways')} ways={account.ways}>
        {account.ways.boleto && <>Quem escolhe o boleto cria a senha sem esperar o banco, e você libera a entrada em <Link className="font-medium text-primary underline-offset-2 hover:underline" to="/platform/pendentes">Pendentes</Link>.</>}
      </PaymentWaysCard>}
      {open === 'connect' && <ConnectAccountDialog onClose={() => setOpen(null)} onConnected={changed(connected ? 'Chave trocada.' : 'Conta conectada. O site já pode cobrar.')} ways={account.ways} />}
      {open === 'ways' && account.ways && <ChangeWaysDialog onChanged={changed('Formas de pagamento salvas. O site já mostra assim.')} onClose={() => setOpen(null)} ways={account.ways} />}
      {open === 'disconnect' && <DisconnectAccountDialog onClose={() => setOpen(null)} onDisconnected={changed('Conta desconectada. O site parou de cobrar.')} />}
    </div>
  );
}
