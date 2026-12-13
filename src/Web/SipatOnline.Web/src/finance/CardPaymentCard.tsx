import { useState } from 'react';
import type { PaymentAccount } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { TurnCardOffDialog, TurnCardOnDialog } from './CardPaymentDialogs';
import { cnpjText } from './format';

/** Whether the site takes credit cards besides Pix, on what terms, and where that is turned on and off. It needs a connected account. */
export function CardPaymentCard({ account, onChange }: { account: PaymentAccount; onChange: (account: PaymentAccount, message: string) => void }) {
  const [open, setOpen] = useState<'on' | 'off' | null>(null);
  const { card } = account;
  const done = (message: string) => (next: PaymentAccount) => { setOpen(null); onChange(next, message); };

  return (
    <Card>
      <CardHeader>
        <div className="flex flex-wrap items-center gap-2.5">
          <CardTitle as="h2">Cartão de crédito</CardTitle>
          <Badge variant={card ? 'success' : 'neutral'}>{card ? 'Ligado' : 'Desligado'}</Badge>
        </div>
        <CardDescription>
          {card ? 'O comprador escolhe entre Pix e cartão. Só a primeira compra com cartão confirma que o PicPay aceita o CNPJ e o token.'
            : 'O site cobra só por Pix. Para ligar o cartão, peça ao PicPay o token do checkout transparente.'}
        </CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        {card && (
          <dl className="m-0 grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
            <dt className="text-muted-foreground">Parcelamento</dt>
            <dd className="m-0 font-medium">{card.installments === 1 ? 'Só à vista' : `Em até ${card.installments}x sem juros`}</dd>
            <dt className="text-muted-foreground">CNPJ da conta</dt>
            <dd className="m-0 font-medium tabular-nums">{cnpjText(card.merchant)}</dd>
            <dt className="text-muted-foreground">Token</dt>
            <dd className="m-0 font-medium">termina em {card.tokenEnd}</dd>
          </dl>
        )}
        <div className="flex flex-wrap gap-2">
          <Button disabled={!account.canKeep} onClick={() => setOpen('on')} variant={card ? 'outline' : 'default'}>{card ? 'Alterar' : 'Ligar o cartão'}</Button>
          {card && <Button onClick={() => setOpen('off')} variant="danger">Desligar</Button>}
        </div>
      </CardContent>
      {open === 'on' && <TurnCardOnDialog card={card} onClose={() => setOpen(null)} onDone={done(card ? 'Cartão alterado.' : 'Cartão ligado. O site já oferece Pix e cartão.')} />}
      {open === 'off' && <TurnCardOffDialog onClose={() => setOpen(null)} onDone={done('Cartão desligado. O site cobra só por Pix.')} />}
    </Card>
  );
}
