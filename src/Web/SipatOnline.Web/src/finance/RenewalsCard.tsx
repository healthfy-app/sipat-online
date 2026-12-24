import { CalendarClock } from 'lucide-react';
import type { FinanceReport } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { money, monthText, type Scenario } from './format';
import { dayLabel } from '@/access/dates';
import { plural } from '@/lib/format';

/** How many renewals are listed before the rest is only counted: two full rows on a wide screen. */
const listed = 6;

/**
 * The companies expected to buy again, the soonest first, in the width of the page under the two charts: beside one of
 * them the list left the other with a hole below. With nobody to renew there is no card.
 */
export function RenewalsCard({ report, scenario }: { report: FinanceReport; scenario: Scenario }) {
  const { months, renewals } = report.forecast;
  const last = months[months.length - 1];
  if (renewals.length === 0) return null;

  return <section aria-labelledby="finance-renewals" className="grid gap-4 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 flex items-center gap-2 text-base font-semibold" id="finance-renewals"><CalendarClock aria-hidden="true" className="size-4 text-muted-foreground" />Próximas renovações</h2>
    <ul className="m-0 grid list-none gap-x-10 gap-y-3 p-0 md:grid-cols-2 xl:grid-cols-3">
      {renewals.slice(0, listed).map(renewal => <li className="flex min-w-0 items-center gap-3 text-sm" key={`${renewal.companyId}-${renewal.day}`}>
        <CompanyAvatar className="size-7 text-xs" name={renewal.company} />
        <span className="grid min-w-0 flex-1">
          <strong className="truncate font-semibold" data-no-translate>{renewal.company}</strong>
          <span className="text-xs text-muted-foreground">{dayLabel(renewal.day)} · {plural(renewal.people, 'pessoa', 'pessoas')}</span>
        </span>
        <span className="font-semibold tabular-nums">{money(renewal.amount[scenario])}</span>
      </li>)}
    </ul>
    {renewals.length > listed && <p className="m-0 text-xs text-muted-foreground">{`e mais ${plural(renewals.length - listed, 'renovação', 'renovações')} até ${last ? monthText(last.year, last.month) : 'o fim do período'}.`}</p>}
  </section>;
}
