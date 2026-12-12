import { useEffect, useState } from 'react';
import { listSiteOrders, type SiteOrderRow } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Card } from '@/components/ui/card';
import { EmptyState } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import { money, when } from './format';

const states = {
  Pending: { label: 'Aguardando pagamento', variant: 'neutral' },
  Paid: { label: 'Pago, falta criar o acesso', variant: 'warning' },
  Active: { label: 'Portal criado', variant: 'success' },
  Refunded: { label: 'Devolvido', variant: 'destructive' },
} as const;

const methods = { Pix: 'Pix', Card: 'Cartão', Boleto: 'Boleto' } as const;

/** The purchases of the site, the newest first: who bought, what, how it was paid and whether the portal already exists. */
export function SiteOrdersTab() {
  const [rows, setRows] = useState<SiteOrderRow[] | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let current = true;
    listSiteOrders().then(
      loaded => { if (current) setRows(loaded); },
      () => { if (current) setError('Não foi possível carregar as compras.'); },
    );
    return () => { current = false; };
  }, []);

  if (error) return <EmptyState title={error} />;
  if (!rows) return <LoadingState>Carregando as compras...</LoadingState>;

  const sold = rows.filter(row => row.status === 'Paid' || row.status === 'Active');
  const waiting = rows.filter(row => row.status === 'Paid').length;
  const totals = [
    ['Vendas pagas', sold.length.toLocaleString('pt-BR')],
    ['Valor vendido', money(sold.reduce((sum, row) => sum + row.value, 0))],
    ['Pagas sem acesso criado', waiting.toLocaleString('pt-BR')],
  ];

  return (
    <>
      <div className="grid gap-3 sm:grid-cols-3">
        {totals.map(([label, value]) => (
          <Card className="grid gap-1 p-4" key={label}>
            <span className="text-sm text-muted-foreground">{label}</span>
            <strong className="text-2xl font-semibold tabular-nums">{value}</strong>
          </Card>
        ))}
      </div>
      {rows.length === 0
        ? <EmptyState title="Nenhuma compra ainda" description="Cada pedido feito no site aparece aqui, do mais novo para o mais antigo, mesmo antes de pagar." />
        : (
          <div className="ops-table"><Table aria-label="Compras do site">
            <TableHeader>
              <TableRow>
                <TableHead scope="col">Quando</TableHead>
                <TableHead scope="col">Empresa</TableHead>
                <TableHead className="max-lg:hidden" scope="col">Quem comprou</TableHead>
                <TableHead className="max-md:hidden" scope="col">Plano</TableHead>
                <TableHead className="text-right" scope="col">Valor</TableHead>
                <TableHead scope="col">Situação</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map(row => (
                <TableRow key={row.id}>
                  <TableCell className="tabular-nums">
                    <span className="block whitespace-nowrap">{when.format(new Date(row.createdAt))}</span>
                    <span className="text-sm text-muted-foreground">{row.number}</span>
                  </TableCell>
                  <TableCell>
                    <span className="block font-medium">{row.company}</span>
                    <span className="block text-sm text-muted-foreground tabular-nums">{row.cnpj}</span>
                    <span className="text-sm text-muted-foreground">{row.key}</span>
                  </TableCell>
                  <TableCell className="max-lg:hidden">
                    <span className="block">{row.name}</span>
                    <a className="block text-sm text-primary underline-offset-4 hover:underline" href={`mailto:${row.email}?subject=${encodeURIComponent(`Seu pedido ${row.number}`)}`}>{row.email}</a>
                    <span className="text-sm text-muted-foreground tabular-nums">{row.phone}</span>
                  </TableCell>
                  <TableCell className="max-md:hidden">
                    <span className="block">{row.plan}</span>
                    <span className="text-sm text-muted-foreground">até {row.people.toLocaleString('pt-BR')} pessoas</span>
                  </TableCell>
                  <TableCell className="text-right whitespace-nowrap tabular-nums">
                    <span className="block">{money(row.value)}</span>
                    <span className="text-sm text-muted-foreground">{methods[row.method]}</span>
                  </TableCell>
                  <TableCell><Badge variant={states[row.status].variant}>{states[row.status].label}</Badge></TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table></div>
        )}
    </>
  );
}
