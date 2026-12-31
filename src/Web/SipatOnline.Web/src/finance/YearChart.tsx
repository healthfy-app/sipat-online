import type { FinanceReport } from '@/api';
import { DrillText } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { yearStep } from './drill/moneyGroups';
import { money, monthNames, shortMonths, type Scenario } from './format';
import { Legend, StackedColumns, type Column } from './StackedColumns';

/** The twelve months of the year as columns: what came in, what is due and the renewals expected in each, which a column opens. */
export function YearChart({ report, scenario, onOpen }: { report: FinanceReport; scenario: Scenario; onOpen: (step: DrillStep) => void }) {
  const thisMonth = report.today.slice(0, 7);
  const columns: Column[] = report.months.map(month => ({
    key: String(month.month),
    label: shortMonths[month.month - 1],
    title: `${monthNames[month.month - 1]} de ${report.year}`,
    strong: thisMonth === `${report.year}-${String(month.month).padStart(2, '0')}`,
    parts: [
      { series: 'received', value: month.received },
      { series: 'toReceive', value: month.toReceive },
      { series: 'renewal', value: month.renewal[scenario] },
    ],
  }));
  const best = report.months.reduce((found, month) => (month.received + month.toReceive > found.received + found.toReceive ? month : found), report.months[0]);
  const sold = best ? best.received + best.toReceive : 0;

  return <section aria-labelledby="finance-chart" className="flex flex-col gap-4 rounded-lg bg-card p-5 shadow-card">
    <header className="flex flex-wrap items-baseline justify-between gap-2">
      <h2 className="m-0 text-base font-semibold" id="finance-chart">Mês a mês · {report.year}</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">
        {sold > 0 && best
          ? <>Melhor mês: <strong className="font-semibold"><DrillText onOpen={() => onOpen(yearStep('vendas', best.month))} says="Ver as vendas">{monthNames[best.month - 1]}</DrillText></strong> · {money(sold)}</>
          : `Nenhuma venda em ${report.year}`}
      </p>
    </header>
    <Legend keys={['received', 'toReceive', 'renewal']} />
    <StackedColumns ariaLabel={`Recebido, a receber e renovação prevista em cada mês de ${report.year}. Os números estão na tabela mês a mês.`} className="flex-1" columns={columns} height="min-h-44"
      onOpen={month => onOpen(yearStep('tudo', Number(month)))} />
  </section>;
}
