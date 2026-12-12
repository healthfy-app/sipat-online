import { Check, Clock, Plus, QrCode, TriangleAlert, Undo2, type LucideIcon } from 'lucide-react';
import type { FinanceCompanyRow, FinanceReport, FinanceSale } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { dayText, money, perPerson, plural, saleStatus, sitePriceOf } from './format';
import { historyStatusNames, type HistoryStatus } from './salesHistory';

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
  waiting: { variant: 'neutral', icon: QrCode },
  refunded: { variant: 'neutral', icon: Undo2 },
};

/** Where a sale stands, in a word and a sign: never by the colour alone. */
export function StatusBadge({ status }: { status: HistoryStatus }) {
  const { variant, icon: Icon } = statusLook[status];
  return <Badge className="gap-1" variant={variant}><Icon aria-hidden="true" className="size-3" />{historyStatusNames[status]}</Badge>;
}

/**
 * The sales of a company in the year, a line each. One written by hand can be changed or taken away; one paid on the
 * site is as the site charged it, and is only shown.
 */
export function SaleLines({ company, report, actions }: { company: FinanceCompanyRow; report: FinanceReport; actions: SaleActions }) {
  return <div className="grid gap-3">
    {company.plan && company.sitePrice !== null && <p className="m-0 text-[0.8125rem] text-muted-foreground">
      Pela tabela do site, o plano {company.plan} para {plural(company.people, 'pessoa', 'pessoas')} custa{' '}
      <strong className="font-semibold text-foreground">{money(company.sitePrice)}</strong> por SIPAT.
    </p>}
    <ul className="m-0 grid list-none gap-2 p-0">
      {company.sales.map(sale => {
        const each = perPerson(sale.value, sale.people);
        const table = sitePriceOf(report.prices, company.plan, sale.people);
        const direct = sale.origin === 'Direct';
        const what = `a venda de ${money(sale.value)} de ${dayText(sale.day)}`;
        return <li className="grid gap-3 rounded-md bg-card p-3 shadow-card sm:grid-cols-[minmax(0,1fr)_auto] sm:items-center" key={sale.id}>
          <div className="grid min-w-0 gap-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant={direct ? 'outline' : 'default'}>{direct ? 'Por fora' : 'Pelo site'}</Badge>
              <StatusBadge status={saleStatus(sale, report.today)} />
              <span className="text-[0.8125rem] text-muted-foreground">
                {dayText(sale.day)} · {plural(sale.people, 'pessoa', 'pessoas')}{each !== null && ` · ${money(each)} por pessoa`}
              </span>
            </div>
            {(sale.number || sale.note || (direct && table)) && <p className="m-0 text-[0.8125rem] wrap-anywhere text-muted-foreground">
              {[sale.number && `Pedido ${sale.number}`, sale.note, direct && table && `Na tabela do site: ${money(table.value)}`].filter(Boolean).join(' · ')}
            </p>}
          </div>
          <div className="flex flex-wrap items-center justify-end gap-2">
            <strong className="mr-1 text-base font-semibold tabular-nums">{money(sale.value)}</strong>
            {direct && <>
              <Button aria-label={`Alterar ${what}`} onClick={() => actions.onEdit(company, sale)} size="sm" variant="outline">Editar</Button>
              <Button aria-label={`Excluir ${what}`} onClick={() => actions.onRemove(company, sale)} size="sm" variant="destructive">Excluir</Button>
            </>}
          </div>
        </li>;
      })}
    </ul>
    {company.id && <div>
      <Button onClick={() => actions.onRegister(company)} size="sm" variant="outline"><Plus aria-hidden="true" />Registrar outra venda</Button>
    </div>}
  </div>;
}
