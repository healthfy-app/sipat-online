import { Check, Copy, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { checkPaymentAccount, type BoletoAccount, type PaymentAccount } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { EmptyState } from '@/components/ui/page';
import LoadingState from '@/LoadingState';
import { AccountSigns } from './AccountSigns';
import { BoletoCard } from './BoletoCard';
import { CardPaymentCard } from './CardPaymentCard';
import { when } from './format';
import { ConnectAccountDialog, DisconnectAccountDialog } from './PaymentAccountDialogs';

/** Where PicPay sends its notices. The operation's own address takes them, whatever the address of the site is. */
const noticeAddress = () => `${window.location.origin}/api/site/payments/picpay`;

const failures = {
  Silent: 'O PicPay não respondeu. Se continuar, confira se ele está fora do ar.',
  Refused: 'O PicPay não aceitou as credenciais. Confira no painel dele e troque aqui.',
  Charge: 'Uma cobrança não pôde ser feita no PicPay. Se as credenciais estiverem certas, confira se o Checkout E-commerce está habilitado no PicPay.',
} as const;

/** The PicPay accounts that receive what the site sells, by Pix and card and by boleto: whether there is one, and where each is connected, changed and taken away. */
export function PaymentAccountTab({ account, boleto, error, onChange, onBoletoChange }: {
  account: PaymentAccount | null; boleto: BoletoAccount | null; error: string;
  onChange: (account: PaymentAccount) => void; onBoletoChange: (account: BoletoAccount) => void;
}) {
  const [notice, setNotice] = useState('');
  const [open, setOpen] = useState<'connect' | 'disconnect' | null>(null);

  if (error) return <EmptyState title={error} />;
  if (!account || !boleto) return <LoadingState>Carregando a conta de pagamento...</LoadingState>;

  const changed = (next: PaymentAccount, message: string) => { onChange(next); setNotice(message); setOpen(null); };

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
            <CardTitle as="h2">Checkout do PicPay</CardTitle>
            <Badge variant={!account.connected ? 'neutral' : account.failing ? 'destructive' : 'success'}>
              {!account.connected ? 'Não conectado' : account.failing ? 'Com falha' : account.chargedAt ? 'Funcionando' : 'Credenciais aceitas'}
            </Badge>
            {account.connected && account.test && <Badge variant="warning">Ambiente de teste</Badge>}
          </div>
          <CardDescription>
            {!account.connected ? (boleto.connected ? 'Sem esta conta, o site cobra só por boleto. Com ela, também por Pix e cartão.' : 'Sem uma conta conectada, o site vende por orçamento e pelo WhatsApp.')
              : account.test ? 'O site cobra no ambiente de teste: nenhum dinheiro é movimentado.'
                : `O site recebe por Pix${account.card ? ' e cartão' : ''} nesta conta.`}
          </CardDescription>
        </CardHeader>
        <CardContent className="grid gap-4">
          {account.connected && (
            <dl className="m-0 grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
              <dt className="text-muted-foreground">client_id</dt>
              <dd className="m-0 font-medium">termina em {account.clientIdEnd}</dd>
              <dt className="text-muted-foreground">Conectado em</dt>
              <dd className="m-0 font-medium tabular-nums">{account.connectedAt && when.format(new Date(account.connectedAt))}</dd>
            </dl>
          )}
          {account.connected && <AccountSigns account={account} failures={failures} onCheck={async () => onChange(await checkPaymentAccount())} signs={[
            { name: 'Última cobrança feita', at: account.chargedAt, none: 'Nenhuma ainda. Só uma compra no site confirma que o PicPay cobra.' },
            { name: 'Último aviso de pagamento', at: account.noticeAt, none: 'Nenhum ainda. O primeiro chega com a primeira venda paga.' },
          ]} />}
          <div className="flex flex-wrap gap-2">
            <Button disabled={!account.canKeep} onClick={() => setOpen('connect')} variant={account.connected ? 'outline' : 'default'}>
              {account.connected ? 'Trocar credenciais' : 'Conectar a conta'}
            </Button>
            {account.connected && <Button onClick={() => setOpen('disconnect')} variant="danger">Desconectar</Button>}
          </div>
        </CardContent>
      </Card>
      {account.connected && <CardPaymentCard account={account} onChange={changed} />}
      <BoletoCard account={boleto} isOnlyWay={!account.connected} onChange={(next, message) => { onBoletoChange(next); if (message) setNotice(message); }} />
      <Card>
        <CardHeader>
          <CardTitle as="h2">Endereço de notificação</CardTitle>
          <CardDescription>Cadastre este endereço no painel do PicPay, em Ajustes, Meu checkout. É por ele que o PicPay avisa que um Pix ou um cartão foi pago. O boleto não usa: o sistema pergunta ao PicPay a cada 15 minutos.</CardDescription>
        </CardHeader>
        <CardContent><NoticeAddress /></CardContent>
      </Card>
      {open === 'connect' && <ConnectAccountDialog onClose={() => setOpen(null)} onConnected={next => changed(next, 'Conta conectada. O site já pode cobrar.')} replacing={account.connected} />}
      {open === 'disconnect' && <DisconnectAccountDialog keepsBoleto={boleto.connected} onClose={() => setOpen(null)} onDisconnected={next => changed(next, boleto.connected ? 'Conta desconectada. O site cobra só por boleto.' : 'Conta desconectada. O site parou de cobrar.')} />}
    </div>
  );
}

function NoticeAddress() {
  const [copied, setCopied] = useState(false);
  const address = noticeAddress();
  const copy = () => navigator.clipboard?.writeText(address).then(() => setCopied(true), () => setCopied(false));
  return (
    <div className="flex flex-wrap items-center gap-2">
      <code className="min-w-0 flex-1 basis-64 break-all rounded-md bg-muted px-3 py-2 text-sm">{address}</code>
      <Button onClick={() => void copy()} variant="outline">
        {copied ? <Check aria-hidden="true" /> : <Copy aria-hidden="true" />}{copied ? 'Copiado' : 'Copiar'}
      </Button>
    </div>
  );
}
