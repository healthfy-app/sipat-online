import { FileDown, Mail } from 'lucide-react';
import { useEffect, useState } from 'react';
import { listQuoteRequests, type QuoteRequestRow } from '@/api';
import { Card } from '@/components/ui/card';
import { EmptyState } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import { money } from './format';
import { brasiliaMoment } from '@/lib/format';

const day = 24 * 60 * 60 * 1000;

/**
 * Who asked for a quote on the site (RAFA-0004): each PDF downloaded or e-mailed, with the name, the e-mail, the
 * company, the plan, the people and the value. The same comes by e-mail to SIPAT Online when the server has one.
 */
export function QuoteRequestsTab() {
  const [rows, setRows] = useState<QuoteRequestRow[] | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let current = true;
    listQuoteRequests().then(
      loaded => { if (current) setRows(loaded); },
      () => { if (current) setError('Não foi possível carregar os pedidos de orçamento.'); },
    );
    return () => { current = false; };
  }, []);

  if (error) return <EmptyState title={error} />;
  if (!rows) return <LoadingState>Carregando os pedidos de orçamento...</LoadingState>;

  const now = Date.now();
  const lastWeek = rows.filter(row => now - new Date(row.requestedAt).getTime() <= 7 * day).length;
  const people = rows.reduce((sum, row) => sum + row.people, 0);

  return (
    <>
      <div className="grid gap-3 sm:grid-cols-3">
        {[['Pedidos', rows.length], ['Nos últimos 7 dias', lastWeek], ['Pessoas orçadas', people]].map(([label, value]) => (
          <Card className="grid gap-1 p-4" key={label}>
            <span className="text-sm text-muted-foreground">{label}</span>
            <strong className="text-2xl font-semibold tabular-nums">{Number(value).toLocaleString('pt-BR')}</strong>
          </Card>
        ))}
      </div>
      {rows.length === 0
        ? <EmptyState title="Nenhum pedido ainda" description="Cada orçamento gerado no site aparece aqui, do mais novo para o mais antigo." />
        : (
          <div className="ops-table"><Table aria-label="Pedidos de orçamento">
            <TableHeader>
              <TableRow>
                <TableHead scope="col">Quando</TableHead>
                <TableHead scope="col">Quem pediu</TableHead>
                <TableHead className="max-md:hidden" scope="col">Empresa</TableHead>
                <TableHead scope="col">Plano</TableHead>
                <TableHead className="text-right" scope="col">Valor</TableHead>
                <TableHead className="max-lg:hidden" scope="col">Como saiu</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map(row => (
                <TableRow key={row.id}>
                  <TableCell className="whitespace-nowrap tabular-nums">{brasiliaMoment(row.requestedAt)}</TableCell>
                  <TableCell>
                    <span className="block font-medium">{row.name}</span>
                    <a className="text-sm text-primary underline-offset-4 hover:underline" href={`mailto:${row.email}?subject=${encodeURIComponent(`Seu orçamento ${row.number}`)}`}>{row.email}</a>
                    {/* the column that says how it left is hidden on narrow screens */}
                    {row.delivery === 'email-held' && <span className="block text-sm font-medium text-destructive lg:hidden">O e-mail não saiu</span>}
                  </TableCell>
                  <TableCell className="max-md:hidden">
                    <span className="block">{row.company ?? '—'}</span>
                    {row.cnpj && <span className="text-sm text-muted-foreground tabular-nums">{row.cnpj}</span>}
                  </TableCell>
                  <TableCell>
                    <span className="block">{row.plan}</span>
                    <span className="text-sm text-muted-foreground">até {row.people.toLocaleString('pt-BR')} pessoas</span>
                  </TableCell>
                  <TableCell className="text-right whitespace-nowrap tabular-nums">{money(row.value)}</TableCell>
                  <TableCell className="max-lg:hidden">
                    <span className="inline-flex items-center gap-1.5">
                      {row.delivery === 'pdf'
                        ? <><FileDown aria-hidden="true" className="size-4" />Baixou o PDF</>
                        : <><Mail aria-hidden="true" className="size-4" />{row.delivery === 'email' ? 'Pediu por e-mail' : 'O e-mail não saiu'}</>}
                    </span>
                    <span className="block text-sm text-muted-foreground">{row.origin === 'compra' ? 'Na tela de compra' : 'Nos planos'} · {row.number}</span>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table></div>
        )}
    </>
  );
}
