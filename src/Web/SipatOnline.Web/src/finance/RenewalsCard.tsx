import { CalendarClock } from 'lucide-react';
import type { FinanceReport } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { DrillText } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { rowName } from '@/drill/openRow';
import { financeCompanyStep } from './drill/FinanceDrill';
import { aheadStep, monthKey } from './drill/moneyGroups';
import { money, monthText, type Scenario } from './format';
import { dayLabel } from '@/access/dates';
import { plural } from '@/lib/format';

/** How many renewals are listed before the rest is only counted: two full rows on a wide screen. */
const listed = 6;

/**
 * The companies expected to buy again, the soonest first, in the width of the page under the two charts: beside one of
 * them the list left the other with a hole below. With nobody to renew there is no card. A company opens its sales, and
 * the count of the rest opens all of them.
 */
export function RenewalsCard({ report, scenario, onOpen }: { report: FinanceReport; scenario: Scenario; onOpen: (step: DrillStep) => void }) {
  const { months } = report.forecast;
  const last = months.at(-1);
  // the report also has the ones of the year on the screen, which may be further than the months ahead
  const renewals = report.forecast.renewals.filter(renewal => last && renewal.day.slice(0, 7) <= monthKey(last.year, last.month));
  if (renewals.length === 0) return null;

  return <section aria-labelledby="finance-renewals" className="grid gap-4 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 flex items-center gap-2 text-base font-semibold" id="finance-renewals"><CalendarClock aria-hidden="true" className="size-4 text-muted-foreground" />Próximas renovações</h2>
    <ul className="m-0 grid list-none gap-x-10 gap-y-3 p-0 md:grid-cols-2 xl:grid-cols-3">
      {renewals.slice(0, listed).map(renewal => <li className="flex min-w-0 items-center gap-3 text-sm" key={`${renewal.companyId}-${renewal.day}`}>
        <CompanyAvatar className="size-7 text-xs" name={renewal.company} />
        <span className="grid min-w-0 flex-1">
          <button className={rowName} onClick={() => onOpen(financeCompanyStep(renewal.companyId))} type="button"><strong className="block truncate font-semibold" data-no-translate>{renewal.company}</strong></button>
          <span className="text-xs text-muted-foreground">{dayLabel(renewal.day)} · {plural(renewal.people, 'pessoa', 'pessoas')}</span>
        </span>
        <span className="font-semibold tabular-nums">{money(renewal.amount[scenario])}</span>
      </li>)}
    </ul>
    {renewals.length > listed && last && <p className="m-0 text-xs">
      <DrillText onOpen={() => onOpen(aheadStep('a-entrar-de-renovacoes'))} says="Ver as renovações">{`e mais ${plural(renewals.length - listed, 'renovação', 'renovações')} até ${monthText(last.year, last.month)}`}</DrillText>
    </p>}
  </section>;
}
