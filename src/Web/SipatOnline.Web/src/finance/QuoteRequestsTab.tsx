import { FileDown, Mail } from 'lucide-react';
import { useCallback, useState } from 'react';
import { listQuoteRequests, type QuoteColumn, type QuoteRequestPage } from '@/api';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import { SortHead, useSort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { money } from './format';
import { brasiliaMoment } from '@/lib/format';
import { useDebounced } from '@/lib/useDebounced';
import { useServerPage } from '@/lib/useServerPage';

const failed = () => 'Não foi possível carregar os pedidos de orçamento.';

/**
 * Who asked for a quote on the site (RAFA-0004): each PDF downloaded or e-mailed, with the name, the e-mail, the
 * company, the plan, the people and the value. The same comes by e-mail to SIPAT Online when the server has one.
 */
export function QuoteRequestsTab() {
  const [query, setQuery] = useState('');
  const search = useDebounced(query.trim(), 300);
  // it opens by the newest; a title asks the server for another order of the whole list, from its first page
  const sort = useSort<QuoteColumn>('when', 'descending', key => (key === 'when' || key === 'value' ? 'descending' : 'ascending'));
  const descending = sort.direction === 'descending';
  const read = useCallback((part: { offset: number; limit: number }) =>
    listQuoteRequests({ ...part, search, sort: sort.key, descending }).then((found): QuoteRequestPage & { search: string } => ({ ...found, search })), [search, sort.key, descending]);
  const { answer, behind, down, busy, page, setPage, size, setSize } = useServerPage(read, failed);

  if (!answer) return down ? <EmptyState title={down} /> : <LoadingState>Carregando os pedidos de orçamento...</LoadingState>;

  const rows = answer.items;
  // nobody asked for a quote yet: there is nothing to look for
  const nobody = !answer.search && !query && answer.totalCount === 0;

  return (
    <>
      <div className="grid gap-3 sm:grid-cols-3">
        {[['Pedidos', answer.totalCount], ['Nos últimos 7 dias', answer.lastWeek], ['Pessoas orçadas', answer.people]].map(([label, value]) => (
          <Card className="grid gap-1 p-4" key={label}>
            <span className="text-sm text-muted-foreground">{label}</span>
            <strong className="text-2xl font-semibold tabular-nums">{Number(value).toLocaleString('pt-BR')}</strong>
          </Card>
        ))}
      </div>
      {!nobody && <Field className="sm:max-w-md" htmlFor="quotes-search" label="Buscar">
        <Input id="quotes-search" onChange={event => setQuery(event.target.value)} placeholder="Nome, e-mail, empresa ou CNPJ" type="search" value={query} />
      </Field>}
      {down && behind && <ErrorNote>{down}</ErrorNote>}
      {rows.length === 0
        ? answer.search
          ? <EmptyState action={<Button onClick={() => setQuery('')} variant="outline">Limpar a busca</Button>} title="Nenhum pedido com essa busca" />
          : <EmptyState title="Nenhum pedido ainda" description="Cada orçamento gerado no site aparece aqui, do mais novo para o mais antigo." />
        : (
          <div><Table panel aria-label="Pedidos de orçamento">
            <TableHeader>
              <TableRow>
                <SortHead column="when" sort={sort}>Quando</SortHead>
                <SortHead column="name" sort={sort}>Quem pediu</SortHead>
                <SortHead className="max-md:hidden" column="company" sort={sort}>Empresa</SortHead>
                <SortHead column="plan" sort={sort}>Plano</SortHead>
                <SortHead className="text-right" column="value" sort={sort}>Valor</SortHead>
                <SortHead className="max-lg:hidden" column="delivery" sort={sort}>Como saiu</SortHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map(row => (
                <TableRow key={row.id}>
                  <TableCell className="whitespace-nowrap tabular-nums">{brasiliaMoment(row.requestedAt)}</TableCell>
                  <TableCell>
                    <span className="block font-medium" data-no-translate>{row.name}</span>
                    <a className="text-sm text-primary underline-offset-4 hover:underline" href={`mailto:${row.email}?subject=${encodeURIComponent(`Seu orçamento ${row.number}`)}`}>{row.email}</a>
                    {/* the column that says how it left is hidden on narrow screens */}
                    {row.delivery === 'email-held' && <span className="block text-sm font-medium text-destructive lg:hidden">O e-mail não saiu</span>}
                  </TableCell>
                  <TableCell className="max-md:hidden">
                    <span className="block" data-no-translate>{row.company ?? '—'}</span>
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
      {answer.totalCount > 0 && <Pagination busy={busy} label="Páginas dos pedidos de orçamento" onPage={setPage} onSize={setSize} page={page} size={size} total={answer.totalCount} />}
    </>
  );
}
