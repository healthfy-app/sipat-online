import type { FinanceReport } from '@/api';
import { DrillNumber } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { cn } from '@/lib/utils';
import { aheadStep, monthKey } from './drill/moneyGroups';
import { money, monthNames, shortMonths, type Scenario } from './format';
import { Legend, StackedColumns, type Column } from './StackedColumns';

const scenarios: { key: Scenario; label: string; means: string }[] = [
  { key: 'sameValue', label: 'Mesmo valor', means: 'Cada empresa renova pelo valor que pagou na última vez.' },
  { key: 'sitePrice', label: 'Tabela do site', means: 'Cada empresa renova pelo preço do site, no plano dela, para as pessoas da última venda.' },
];

/**
 * What is still to come in from this month to the same month of next year: what was sold and not paid yet, and the
 * renewal each sale is expected to bring a year later, by the value paid or by the site's table. Each amount opens what
 * it adds up.
 */
export function ForecastCard({ report, scenario, onScenario, onOpen }: {
  report: FinanceReport; scenario: Scenario; onScenario: (scenario: Scenario) => void; onOpen: (step: DrillStep) => void;
}) {
  const { months } = report.forecast;
  const due = months.reduce((sum, month) => sum + month.toReceive, 0);
  const expected = months.reduce((sum, month) => sum + month.renewal[scenario], 0);
  const last = months[months.length - 1];
  const columns: Column[] = months.map((month, index) => ({
    key: monthKey(month.year, month.month),
    label: shortMonths[month.month - 1],
    under: index === 0 || month.month === 1 ? String(month.year) : undefined,
    title: `${monthNames[month.month - 1]} de ${month.year}`,
    strong: index === 0,
    parts: [{ series: 'toReceive', value: month.toReceive }, { series: 'renewal', value: month.renewal[scenario] }],
  }));

  return <section aria-labelledby="finance-forecast" className="grid content-start gap-4 rounded-lg bg-card p-5 shadow-card">
    <header className="flex flex-wrap items-center justify-between gap-3">
      <h2 className="m-0 text-base font-semibold" id="finance-forecast">Projeção · próximos 12 meses</h2>
      <div aria-label="Como calcular a renovação" className="inline-flex rounded-lg bg-muted p-1" role="group">
        {scenarios.map(item => <button aria-pressed={scenario === item.key}
          className={cn('m-0 min-h-8 cursor-pointer rounded-md border-0 px-3 text-[0.8125rem] font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
            scenario === item.key ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
          key={item.key} onClick={() => onScenario(item.key)} type="button">{item.label}</button>)}
      </div>
    </header>
    <div className="grid gap-1">
      <strong className="text-[1.75rem] leading-none font-semibold tracking-tight">
        <DrillNumber className="text-foreground" onOpen={() => onOpen(aheadStep('a-entrar'))} says="Ver as vendas e as renovações" value={due + expected}>{money(due + expected)}</DrillNumber>
      </strong>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">
        a entrar até {last ? `${monthNames[last.month - 1]} de ${last.year}` : 'o ano que vem'}:{' '}
        <DrillNumber onOpen={() => onOpen(aheadStep('a-entrar-de-vendas'))} says="Ver as vendas" value={due}>{money(due)}</DrillNumber> já vendidos e{' '}
        <DrillNumber onOpen={() => onOpen(aheadStep('a-entrar-de-renovacoes'))} says="Ver as renovações" value={expected}>{money(expected)}</DrillNumber> de renovações.
        {' '}{scenarios.find(item => item.key === scenario)?.means}
      </p>
    </div>
    <Legend keys={['toReceive', 'renewal']} />
    <StackedColumns ariaLabel="A receber e renovação prevista em cada um dos próximos meses. Os números estão na tabela a seguir." columns={columns} height="h-36"
      onOpen={month => onOpen(aheadStep('a-entrar', month))} />
    <table className="sr-only">
      <caption>Projeção mês a mês</caption>
      <thead><tr><th scope="col">Mês</th><th scope="col">A receber</th><th scope="col">Renovação prevista</th></tr></thead>
      <tbody>
        {months.map(month => <tr key={`${month.year}-${month.month}`}>
          <th scope="row">{monthNames[month.month - 1]} de {month.year}</th><td>{money(month.toReceive)}</td><td>{money(month.renewal[scenario])}</td>
        </tr>)}
      </tbody>
    </table>
  </section>;
}
