import type { PaymentAccount, PaymentStanding } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { brasiliaMoment } from '@/lib/format';
import { AccountHealth } from './AccountHealth';
import { Facts } from './Facts';

const moment = (at: string | null) => (at ? brasiliaMoment(at) : null);

/** The account itself: whether it is connected, how it is doing and what can be done with it. */
export function AsaasCard({ account, standing, asking, problem, onCheck, onOpen }: {
  account: PaymentAccount; standing: PaymentStanding | null; asking: boolean; problem: string;
  onCheck: () => void; onOpen: (dialog: 'connect' | 'disconnect') => void;
}) {
  const { connected } = account;
  return (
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
          {connected && <Button disabled={asking} onClick={onCheck}>{asking ? 'Testando...' : 'Testar a conexão'}</Button>}
          <Button disabled={!account.canKeep} onClick={() => onOpen('connect')} variant={connected ? 'outline' : 'default'}>{connected ? 'Trocar a chave' : 'Conectar o Asaas'}</Button>
          {connected && <Button onClick={() => onOpen('disconnect')} variant="danger">Desconectar</Button>}
        </div>
      </CardContent>
    </Card>
  );
}
