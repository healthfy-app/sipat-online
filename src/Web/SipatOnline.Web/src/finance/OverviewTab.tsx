import { Plus, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { FinanceReport } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { DrillText } from '@/drill/DrillNumber';
import { useDrill } from '@/drill/useDrill';
import { CompanyRows } from './CompanyRows';
import { FinanceDrill } from './drill/FinanceDrill';
import { lateStep } from './drill/moneyGroups';
import { moneyLines } from './drill/moneyLines';
import { FinanceHero } from './FinanceHero';
import { ForecastCard } from './ForecastCard';
import { money, type Scenario } from './format';
import { MonthsTable } from './MonthsTable';
import { RenewalsCard } from './RenewalsCard';
import type { SaleActions } from './SaleLines';
import { YearChart } from './YearChart';
import { plural } from '@/lib/format';

/** The year in numbers: what came in, what is expected, month by month and company by company. Each number opens what it adds up. */
export function OverviewTab({ report, actions, onNewSale }: { report: FinanceReport; actions: SaleActions; onNewSale: () => void }) {
  const [scenario, setScenario] = useState<Scenario>('sameValue');
  const drill = useDrill();
  const { totals } = report;
  const moved = totals.sales > 0 || totals.renewal.sameValue > 0 || totals.renewal.sitePrice > 0;
  const late = moneyLines(report, scenario).filter(line => line.status === 'late');
  const ahead = report.forecast.months.some(month => month.toReceive > 0 || month.renewal.sameValue > 0);

  return <>
    {totals.overdue > 0 && <p className="m-0 flex items-start gap-2 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
      <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      <span>{money(totals.overdue)} em atraso, em <DrillText className="text-inherit underline" onOpen={() => drill.open(lateStep)} says="Ver as vendas em atraso">{plural(totals.overdueSales, 'venda', 'vendas')}</DrillText>: a data passou e o pagamento não foi marcado como recebido.
        {late.some(sale => sale.origin === 'Direct') && ' Abra a empresa e edite a venda quando o dinheiro entrar.'}
        {late.some(sale => sale.origin === 'Site') && <> As compras por boleto se acertam em <Link className="underline underline-offset-2" to="/platform/pendentes">Pendentes</Link>.</>}</span>
    </p>}
    <FinanceHero onOpen={drill.open} report={report} scenario={scenario} />
    {(moved || ahead) && <div className="grid gap-4 xl:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
      <YearChart onOpen={drill.open} report={report} scenario={scenario} />
      <ForecastCard onOpen={drill.open} onScenario={setScenario} report={report} scenario={scenario} />
    </div>}
    <RenewalsCard onOpen={drill.open} report={report} scenario={scenario} />
    {moved
      ? <MonthsTable onOpen={drill.open} report={report} scenario={scenario} />
      : <EmptyState action={<Button onClick={onNewSale}><Plus aria-hidden="true" />Registrar venda</Button>}
        description="Registre aqui as vendas feitas por fora do site. As que forem pagas pelo site entram sozinhas, assim que o pagamento for confirmado."
        title={`Nenhuma venda em ${report.year}`} />}
    <CompanyRows actions={actions} report={report} />
    <FinanceDrill actions={actions} drill={drill} report={report} scenario={scenario} />
  </>;
}
