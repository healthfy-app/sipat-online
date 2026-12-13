import { Check, Copy, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { checkPaymentAccount, type PaymentAccount } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { EmptyState } from '@/components/ui/page';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { CardPaymentCard } from './CardPaymentCard';
import { when } from './format';
import { ConnectAccountDialog, DisconnectAccountDialog } from './PaymentAccountDialogs';

/** Where PicPay sends its notices. The operation's own address takes them, whatever the address of the site is. */
const noticeAddress = () => `${window.location.origin}/api/site/payments/picpay`;

/** The PicPay account that receives what the site sells: whether there is one, and where it is connected, changed and taken away. */
export function PaymentAccountTab({ account, error, onChange }: { account: PaymentAccount | null; error: string; onChange: (account: PaymentAccount) => void }) {
  const [notice, setNotice] = useState('');
  const [open, setOpen] = useState<'connect' | 'disconnect' | null>(null);

  if (error) return <EmptyState title={error} />;
  if (!account) return <LoadingState>Carregando a conta de pagamento...</LoadingState>;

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
            <CardTitle as="h2">PicPay</CardTitle>
            <Badge variant={!account.connected ? 'neutral' : account.failing ? 'destructive' : 'success'}>
              {!account.connected ? 'Não conectado' : account.failing ? 'Com falha' : account.chargedAt ? 'Funcionando' : 'Credenciais aceitas'}
            </Badge>
            {account.connected && account.test && <Badge variant="warning">Ambiente de teste</Badge>}
          </div>
          <CardDescription>
            {!account.connected ? 'Sem uma conta conectada, o site vende por orçamento e pelo WhatsApp.'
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
          {account.connected && <Signs account={account} onChange={onChange} />}
          <div className="flex flex-wrap gap-2">
            <Button disabled={!account.canKeep} onClick={() => setOpen('connect')} variant={account.connected ? 'outline' : 'default'}>
              {account.connected ? 'Trocar credenciais' : 'Conectar a conta'}
            </Button>
            {account.connected && <Button onClick={() => setOpen('disconnect')} variant="danger">Desconectar</Button>}
          </div>
        </CardContent>
      </Card>
      {account.connected && <CardPaymentCard account={account} onChange={changed} />}
      <Card>
        <CardHeader>
          <CardTitle as="h2">Endereço de notificação</CardTitle>
          <CardDescription>Cadastre este endereço no painel do PicPay, em Ajustes, Meu checkout. É por ele que o PicPay avisa que um pagamento foi feito.</CardDescription>
        </CardHeader>
        <CardContent><NoticeAddress /></CardContent>
      </Card>
      {open === 'connect' && <ConnectAccountDialog onClose={() => setOpen(null)} onConnected={next => changed(next, 'Conta conectada. O site já pode cobrar.')} replacing={account.connected} />}
      {open === 'disconnect' && <DisconnectAccountDialog onClose={() => setOpen(null)} onDisconnected={next => changed(next, 'Conta desconectada. O site parou de cobrar.')} />}
    </div>
  );
}

const failures = {
  Silent: 'O PicPay não respondeu. Se continuar, confira se ele está fora do ar.',
  Refused: 'O PicPay não aceitou as credenciais. Confira no painel dele e troque aqui.',
  Charge: 'Uma cobrança não pôde ser feita no PicPay. Se as credenciais estiverem certas, confira se o Checkout E-commerce está habilitado no PicPay.',
} as const;

const moment = (at: string | null) => (at ? when.format(new Date(at)) : null);

/** What tells whether the payments work: the server asks PicPay every few minutes, and here it is asked right away. */
function Signs({ account, onChange }: { account: PaymentAccount; onChange: (account: PaymentAccount) => void }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [checked, setChecked] = useState(false);

  const check = async () => {
    setBusy(true); setError(''); setChecked(false);
    try { onChange(await checkPaymentAccount()); setChecked(true); } catch (failure) { setError(getErrorMessage(failure)); } finally { setBusy(false); }
  };

  return (
    <div className="grid gap-3 rounded-md bg-muted/60 p-4">
      {account.failing && account.failure && <p className="m-0 flex items-start gap-2 text-sm font-medium text-destructive" role="alert"><TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />{failures[account.failure]}</p>}
      <dl className="m-0 grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
        <dt className="text-muted-foreground">Última resposta do PicPay</dt>
        <dd className="m-0 font-medium tabular-nums">{moment(account.answeredAt) ?? 'Nenhuma ainda'}</dd>
        <dt className="text-muted-foreground">Última cobrança feita</dt>
        <dd className="m-0 font-medium tabular-nums">{moment(account.chargedAt) ?? 'Nenhuma ainda. Só uma compra no site confirma que o PicPay cobra.'}</dd>
        <dt className="text-muted-foreground">Último aviso de pagamento</dt>
        <dd className="m-0 font-medium tabular-nums">{moment(account.noticeAt) ?? 'Nenhum ainda. O primeiro chega com a primeira venda paga.'}</dd>
        <dt className="text-muted-foreground">Última falha</dt>
        <dd className="m-0 font-medium tabular-nums">{account.failedAt ? `${moment(account.failedAt)}${!account.failing && account.failure ? ` · ${failures[account.failure]}` : ''}` : 'Nenhuma'}</dd>
      </dl>
      <div className="flex flex-wrap items-center gap-3">
        <Button disabled={busy} onClick={() => void check()} size="sm" variant="outline">{busy ? 'Testando...' : 'Testar agora'}</Button>
        <span className="text-sm text-muted-foreground" role="status">{error || (checked && (!account.failing || account.failure === 'Charge') ? 'O PicPay aceitou as credenciais.' : 'Testa as credenciais. Nada é cobrado.')}</span>
      </div>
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
