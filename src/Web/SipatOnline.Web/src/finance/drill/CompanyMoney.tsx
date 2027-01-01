import { ArrowUpRight, CalendarClock } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { FinanceCompanyRow, FinanceReport } from '@/api';
import { dayLabel } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { plural } from '@/lib/format';
import { money } from '../format';
import { SaleLines, type SaleActions } from '../SaleLines';

/** A company behind a number: its sales of the year and what it still owes of others, to change them right here, and when it is expected to buy again. */
export function CompanyMoney({ company, report, actions }: { company: FinanceCompanyRow; report: FinanceReport; actions: SaleActions }) {
  const renewals = company.id ? report.forecast.renewals.filter(renewal => renewal.companyId === company.id) : [];
  return <div className="grid gap-5">
    <SaleLines actions={actions} company={{ ...company, sales: [...company.sales, ...company.otherYears] }} report={report} />
    {renewals.length > 0 && <section aria-label="Renovações previstas" className="grid gap-2">
      <h3 className="m-0 flex items-center gap-2 text-sm font-semibold"><CalendarClock aria-hidden="true" className="size-4 text-muted-foreground" />Renovações previstas</h3>
      <ul className="m-0 grid list-none gap-2 p-0 text-sm">
        {renewals.map((renewal, index) => <li className="grid gap-0.5" key={index}>
          <span className="font-medium tabular-nums">{dayLabel(renewal.day)} · {plural(renewal.people, 'pessoa', 'pessoas')}</span>
          <span className="text-[0.8125rem] text-muted-foreground">{`${money(renewal.amount.sameValue)} pelo mesmo valor, ${money(renewal.amount.sitePrice)} pela tabela do site`}</span>
        </li>)}
      </ul>
    </section>}
    {company.id && <Button asChild className="justify-self-start" size="sm" variant="ghost"><Link to={`/platform/companies/${company.id}`}>Abrir a página da empresa<ArrowUpRight aria-hidden="true" /></Link></Button>}
  </div>;
}
