import type { ReactNode } from 'react';
import type { PaymentWays } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { plural } from '@/lib/format';

/** The ways to pay the site offers now, and the door to change them. */
export function PaymentWaysCard({ ways, onEdit, children }: { ways: PaymentWays; onEdit: () => void; children?: ReactNode }) {
  const lines = [
    { name: 'Pix', on: ways.pix, detail: 'Confirma em segundos' },
    { name: 'Cartão de crédito', on: ways.card, detail: 'À vista, na página do Asaas' },
    { name: 'Boleto', on: ways.boleto, detail: `Vence ${plural(ways.dueInDays, 'dia', 'dias')} depois da compra` },
  ];
  return (
    <Card>
      <CardHeader>
        <CardTitle as="h2">Formas de pagamento</CardTitle>
        <CardDescription>O que o comprador pode escolher no site.{children && <>{' '}{children}</>}</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <ul className="m-0 grid list-none divide-y divide-border p-0">
          {lines.map(({ name, on, detail }) => (
            <li className="flex items-center justify-between gap-4 py-2.5 first:pt-0 last:pb-0" key={name}>
              <span className="grid gap-0.5 text-sm"><strong className="font-semibold">{name}</strong>{on && <span className="text-muted-foreground">{detail}</span>}</span>
              <Badge variant={on ? 'success' : 'neutral'}>{on ? 'Ligado' : 'Desligado'}</Badge>
            </li>
          ))}
        </ul>
        <div><Button onClick={onEdit} variant="outline">Mudar as formas de pagamento</Button></div>
      </CardContent>
    </Card>
  );
}
