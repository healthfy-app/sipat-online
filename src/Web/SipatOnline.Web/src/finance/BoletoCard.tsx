import { useState } from 'react';
import { Link } from 'react-router-dom';
import { checkBoletoAccount, type BoletoAccount } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { AccountSigns } from './AccountSigns';
import { TurnBoletoOffDialog, TurnBoletoOnDialog } from './BoletoDialogs';
import { plural, when } from './format';

const failures = {
  Silent: 'O PicPay não respondeu. Se continuar, confira se ele está fora do ar.',
  Refused: 'O PicPay não aceitou as credenciais do boleto. Confira no painel dele e troque aqui.',
  Charge: 'Um boleto não pôde ser emitido no PicPay. Se as credenciais estiverem certas, confira se os boletos estão habilitados na conta.',
} as const;

/**
 * Whether the site takes boletos, and where that is turned on and off. They are a product of PicPay apart from the
 * checkout, with credentials of their own: the site can have one without the other.
 */
export function BoletoCard({ account, isOnlyWay, onChange }: {
  account: BoletoAccount;
  /** No other way to pay is on. */
  isOnlyWay: boolean;
  onChange: (account: BoletoAccount, message?: string) => void;
}) {
  const [open, setOpen] = useState<'on' | 'off' | null>(null);
  const done = (message: string) => (next: BoletoAccount) => { setOpen(null); onChange(next, message); };

  return (
    <Card>
      <CardHeader>
        <div className="flex flex-wrap items-center gap-2.5">
          <CardTitle as="h2">Boleto</CardTitle>
          <Badge variant={!account.connected ? 'neutral' : account.failing ? 'destructive' : 'success'}>
            {!account.connected ? 'Desligado' : account.failing ? 'Com falha' : account.chargedAt ? 'Funcionando' : 'Credenciais aceitas'}
          </Badge>
        </div>
        <CardDescription>
          {account.connected
            ? <>Quem escolhe o boleto cria a senha sem esperar o banco, e você libera a entrada em <Link className="font-medium text-primary underline-offset-2 hover:underline" to="/platform/pendentes">Pendentes</Link>.</>
            : 'É um produto à parte do PicPay, com credenciais próprias: no painel dele, em Integrações, na aba Boletos.'}
        </CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        {account.connected && <>
          <dl className="m-0 grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
            <dt className="text-muted-foreground">Vencimento</dt>
            <dd className="m-0 font-medium">{plural(account.dueInDays ?? 0, 'dia', 'dias')} depois da compra</dd>
            <dt className="text-muted-foreground">client_id</dt>
            <dd className="m-0 font-medium">termina em {account.clientIdEnd}</dd>
            <dt className="text-muted-foreground">Ligado em</dt>
            <dd className="m-0 font-medium tabular-nums">{account.connectedAt && when.format(new Date(account.connectedAt))}</dd>
          </dl>
          <AccountSigns account={account} failures={failures} onCheck={async () => onChange(await checkBoletoAccount())}
            signs={[{ name: 'Último boleto emitido', at: account.chargedAt, none: 'Nenhum ainda. Só uma compra no site confirma que o PicPay emite.' }]} />
        </>}
        <div className="flex flex-wrap gap-2">
          <Button aria-label={account.connected ? 'Alterar o boleto' : undefined} disabled={!account.canKeep} onClick={() => setOpen('on')} variant={account.connected ? 'outline' : 'default'}>{account.connected ? 'Alterar' : 'Ligar o boleto'}</Button>
          {account.connected && <Button aria-label="Desligar o boleto" onClick={() => setOpen('off')} variant="danger">Desligar</Button>}
        </div>
      </CardContent>
      {open === 'on' && <TurnBoletoOnDialog account={account} onClose={() => setOpen(null)} onDone={done(account.connected ? 'Boleto alterado.' : 'Boleto ligado. O comprador já pode escolher o boleto no site.')} />}
      {open === 'off' && <TurnBoletoOffDialog isOnlyWay={isOnlyWay} onClose={() => setOpen(null)} onDone={done('Boleto desligado. O site parou de oferecer.')} />}
    </Card>
  );
}
