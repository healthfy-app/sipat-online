import { Download, TriangleAlert } from 'lucide-react';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { listSiteOrders, type FinanceReport, type SiteOrderRow } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import { JoinToCompany, OrderMarks } from '@/entries/JoinToCompany';
import { downloadSales } from './exportSheet';
import { money, perPerson } from './format';
import { PendingLink, StatusBadge, type SaleActions } from './SaleLines';
import { filterSales, historyStatusNames, salesHistory, type HistoryFilter, type HistorySale, type HistoryStatus } from './salesHistory';
import { getErrorMessage } from '@/lib/errorMessage';
import { dayLabel } from '@/access/dates';
import { plural } from '@/lib/format';

const everything: HistoryFilter = { text: '', origin: '', status: '' };

/** The history: every sale of the year in one list, the ones paid on the site and the ones written by hand, to find, change and export. */
export function SalesTab({ report, actions }: { report: FinanceReport; actions: Pick<SaleActions, 'onEdit' | 'onRemove'> }) {
  const [orders, setOrders] = useState<SiteOrderRow[] | null>(null);
  const [error, setError] = useState('');
  const [filter, setFilter] = useState(everything);

  const load = useCallback(() => {
    let current = true;
    setError('');
    listSiteOrders().then(
      loaded => { if (current) setOrders(loaded); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, []);
  useEffect(() => load(), [load]);

  const sales = useMemo(() => salesHistory(report, orders ?? []), [report, orders]);
  if (!orders && !error) return <LoadingState>Carregando as vendas...</LoadingState>;

  const shown = filterSales(sales, filter);
  // of any year: who paid on the last day of one is still waiting on the first of the next
  const noAccess = (orders ?? []).filter(order => order.status === 'Paid' && !order.keptOut).map(order => order.company);
  const change = (part: Partial<HistoryFilter>) => setFilter(now => ({ ...now, ...part }));

  return <>
    {error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
      <p className="m-0 text-sm font-medium text-destructive">Não foi possível carregar as compras do site: faltam os dados de quem comprou e as que ainda não foram pagas. {error}</p>
      <Button onClick={load} size="sm" variant="outline">Tentar novamente</Button>
    </div>}
    {noAccess.length > 0 && <p className="m-0 flex items-start gap-2 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning">
      <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      <span>{plural(noAccess.length, 'compra paga ainda sem o acesso criado', 'compras pagas ainda sem o acesso criado')}: {noAccess.join(', ')}. O link foi por e-mail para quem comprou; vale um contato.</span>
    </p>}
    <div className="flex flex-wrap items-end gap-3">
      <Field className="min-w-52 flex-1" htmlFor="sales-search" label="Buscar">
        <Input id="sales-search" onChange={event => change({ text: event.target.value })} placeholder="Empresa, comprador, pedido ou CNPJ" type="search" value={filter.text} />
      </Field>
      <Field htmlFor="sales-origin" label="Origem">
        <NativeSelect id="sales-origin" onChange={event => change({ origin: event.target.value as HistoryFilter['origin'] })} value={filter.origin}>
          <option value="">Todas</option><option value="Site">Pelo site</option><option value="Direct">Por fora</option>
        </NativeSelect>
      </Field>
      <Field htmlFor="sales-status" label="Situação">
        <NativeSelect id="sales-status" onChange={event => change({ status: event.target.value as HistoryFilter['status'] })} value={filter.status}>
          <option value="">Todas</option>
          {(Object.keys(historyStatusNames) as HistoryStatus[]).map(status => <option key={status} value={status}>{historyStatusNames[status]}</option>)}
        </NativeSelect>
      </Field>
      <Button disabled={shown.length === 0} onClick={() => downloadSales(report.year, shown)} variant="outline"><Download aria-hidden="true" />Exportar</Button>
    </div>
    {sales.length === 0
      ? <EmptyState description="As compras do site aparecem aqui sozinhas, mesmo antes de pagas. As vendas por fora entram em Registrar venda." title={`Nenhuma venda em ${report.year}`} />
      : shown.length === 0
        ? <EmptyState action={<Button onClick={() => setFilter(everything)} variant="outline">Limpar a busca</Button>} title="Nenhuma venda com essa busca" />
        : <>
          <p className="m-0 text-sm text-muted-foreground" role="status">
            {shown.length.toLocaleString('pt-BR')} na lista · <strong className="font-semibold text-foreground tabular-nums">{money(received(shown))}</strong> recebidos
          </p>
          <div className="ops-table"><Table aria-label={`Vendas de ${report.year}`}>
            <TableHeader><TableRow>
              <TableHead scope="col">Data</TableHead>
              <TableHead scope="col">Empresa</TableHead>
              <TableHead className="max-lg:hidden" scope="col">Quem comprou</TableHead>
              <TableHead className="max-md:hidden" scope="col">Pessoas</TableHead>
              <TableHead className="text-right" scope="col">Valor</TableHead>
              <TableHead scope="col">Situação</TableHead>
              <TableHead scope="col"><span className="sr-only">Ações</span></TableHead>
            </TableRow></TableHeader>
            <TableBody>{shown.map(sale => <SaleRow actions={actions} key={sale.key} onJoined={load} sale={sale} />)}</TableBody>
          </Table></div>
        </>}
  </>;
}

const received = (sales: HistorySale[]) => sales.reduce((sum, sale) => sum + (sale.status === 'received' ? sale.value : 0), 0);

function SaleRow({ sale, actions, onJoined }: { sale: HistorySale; actions: Pick<SaleActions, 'onEdit' | 'onRemove'>; onJoined: () => void }) {
  const { buyer, direct } = sale;
  const each = perPerson(sale.value, sale.people);
  const what = `a venda de ${money(sale.value)} para ${sale.company}`;
  return <TableRow>
    <TableCell className="whitespace-nowrap tabular-nums">
      <span className="block">{dayLabel(sale.day)}</span>
      <span className="text-sm text-muted-foreground">{sale.origin === 'Site' ? 'Pelo site' : 'Por fora'}</span>
    </TableCell>
    <TableCell>
      <span className="block font-medium">{sale.company}</span>
      {sale.order && <span className="mb-0.5 flex flex-wrap items-center gap-1"><OrderMarks order={sale.order} /></span>}
      <span className="text-sm text-muted-foreground tabular-nums">{[sale.plan, sale.number && `Pedido ${sale.number}`].filter(Boolean).join(' · ')}</span>
    </TableCell>
    <TableCell className="max-lg:hidden">
      {buyer ? <>
        <span className="block">{buyer.name}</span>
        <a className="block text-sm text-primary underline-offset-4 hover:underline" href={`mailto:${buyer.email}?subject=${encodeURIComponent(`Seu pedido ${sale.number}`)}`}>{buyer.email}</a>
        <span className="text-sm text-muted-foreground tabular-nums">{buyer.phone}</span>
      </> : <span className="text-sm wrap-anywhere text-muted-foreground">{sale.note ?? '—'}</span>}
    </TableCell>
    <TableCell className="max-md:hidden tabular-nums">{sale.people.toLocaleString('pt-BR')}</TableCell>
    <TableCell className="text-right whitespace-nowrap tabular-nums">
      <span className="block font-medium">{money(sale.value)}</span>
      {each !== null && <span className="text-sm text-muted-foreground">{money(each)} por pessoa</span>}
    </TableCell>
    <TableCell><span className="grid justify-items-start gap-1"><StatusBadge status={sale.status} />{sale.noAccess && <Badge variant="warning">Sem acesso criado</Badge>}</span></TableCell>
    <TableCell>{sale.order && <span className="flex justify-end"><JoinToCompany onJoined={() => onJoined()} order={sale.order} /></span>}{!direct && (sale.status === 'due' || sale.status === 'late') && <span className="flex justify-end"><PendingLink what={what} /></span>}{direct && <span className="flex justify-end gap-2">
      <Button aria-label={`Alterar ${what}`} onClick={() => actions.onEdit(direct.company, direct.sale)} size="sm" variant="outline">Editar</Button>
      <Button aria-label={`Excluir ${what}`} onClick={() => actions.onRemove(direct.company, direct.sale)} size="sm" variant="destructive">Excluir</Button>
    </span>}</TableCell>
  </TableRow>;
}
