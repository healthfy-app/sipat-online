import { Check, Clock, Hourglass, Plus, TriangleAlert, Undo2, type LucideIcon } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { FinanceCompanyRow, FinanceReport, FinanceSale } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { money, originNames, perPerson, saleStatus, sitePriceOf } from './format';
import { historyStatusNames, type HistoryStatus } from './salesHistory';
import { dayLabel } from '@/access/dates';
import { plural } from '@/lib/format';

/** What the page does with a sale: write a new one for a company, change one or take one away. */
export interface SaleActions {
  onRegister: (company: FinanceCompanyRow) => void;
  onEdit: (company: FinanceCompanyRow, sale: FinanceSale) => void;
  onRemove: (company: FinanceCompanyRow, sale: FinanceSale) => void;
}

const statusLook: Record<HistoryStatus, { variant: 'success' | 'warning' | 'destructive' | 'neutral'; icon: LucideIcon }> = {
  received: { variant: 'success', icon: Check },
  due: { variant: 'warning', icon: Clock },
  late: { variant: 'destructive', icon: TriangleAlert },
  waiting: { variant: 'neutral', icon: Hourglass },
  refunded: { variant: 'neutral', icon: Undo2 },
};

/** To where a purchase by boleto is settled: it is the operation that says it was paid when the bank does not. */
export const PendingLink = ({ what }: { what: string }) => <Button asChild size="sm" variant="outline"><Link aria-label={`Ver em Pendentes ${what}`} to="/platform/pendentes">Ver em Pendentes</Link></Button>;

/** Where a sale stands, in a word and a sign: never by the colour alone. */
export function StatusBadge({ status }: { status: HistoryStatus }) {
  const { variant, icon: Icon } = statusLook[status];
  return <Badge className="gap-1" variant={variant}><Icon aria-hidden="true" className="size-3" />{historyStatusNames[status]}</Badge>;
}

/**
 * The sales of a company in the year, a line each. One written by hand can be changed or taken away; one of the site is
 * as the site charged it, and is only shown. A company that came in before paying is settled in its own page.
 */
export function SaleLines({ company, report, actions }: { company: FinanceCompanyRow; report: FinanceReport; actions: SaleActions }) {
  return <div className="grid gap-3">
    {company.plan && company.sitePrice !== null && <p className="m-0 text-[0.8125rem] text-muted-foreground">
      Pela tabela do site, o plano {company.plan} para {plural(company.people, 'pessoa', 'pessoas')} custa{' '}
      <strong className="font-semibold text-foreground">{money(company.sitePrice)}</strong> por SIPAT.
    </p>}
    {company.sales.length > 0 && <ul className="m-0 grid list-none gap-2 p-0">
      {company.sales.map(sale => {
        const each = perPerson(sale.value, sale.people);
        const table = sitePriceOf(report.prices, company.plan, sale.people);
        const direct = sale.origin === 'Direct';
        const what = `a venda de ${money(sale.value)} de ${dayLabel(sale.day)}`;
        return <li className="grid gap-3 rounded-md bg-card p-3 shadow-card sm:grid-cols-[minmax(0,1fr)_auto] sm:items-center" key={sale.id}>
          <div className="grid min-w-0 gap-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant={direct ? 'outline' : 'default'}>{originNames[sale.origin]}</Badge>
              <StatusBadge status={saleStatus(sale, report.today)} />
              <span className="text-[0.8125rem] text-muted-foreground">
                {dayLabel(sale.day)} · {plural(sale.people, 'pessoa', 'pessoas')}{each !== null && ` · ${money(each)} por pessoa`}
              </span>
            </div>
            {(sale.number || sale.note || (direct && table)) && <p className="m-0 text-[0.8125rem] wrap-anywhere text-muted-foreground">
              {sale.number && `Pedido ${sale.number}`}
              {sale.note && <>{sale.number && ' · '}<span data-no-translate>{sale.note}</span></>}
              {direct && table && <>{(sale.number || sale.note) && ' · '}{`Na tabela do site: ${money(table.value)}`}</>}
            </p>}
          </div>
          <div className="flex flex-wrap items-center justify-end gap-2">
            <strong className="mr-1 text-base font-semibold tabular-nums">{money(sale.value)}</strong>
            {direct && <>
              <Button aria-label={`Alterar ${what}`} onClick={() => actions.onEdit(company, sale)} size="sm" variant="outline">Editar</Button>
              <Button aria-label={`Excluir ${what}`} onClick={() => actions.onRemove(company, sale)} size="sm" variant="destructive">Excluir</Button>
            </>}
            {!direct && !sale.received && <PendingLink what={what} />}
          </div>
        </li>;
      })}
    </ul>}
    {company.id && <div>
      <Button onClick={() => actions.onRegister(company)} size="sm" variant="outline"><Plus aria-hidden="true" />{company.sales.length > 0 ? 'Registrar outra venda' : 'Registrar venda'}</Button>
    </div>}
  </div>;
}
