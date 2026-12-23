import { Plus, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { FinanceReport } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { CompanyRows } from './CompanyRows';
import { FinanceHero } from './FinanceHero';
import { ForecastCard } from './ForecastCard';
import { money, saleStatus, type Scenario } from './format';
import { MonthsTable } from './MonthsTable';
import { RenewalsCard } from './RenewalsCard';
import type { SaleActions } from './SaleLines';
import { YearChart } from './YearChart';
import { plural } from '@/lib/format';

/** The year in numbers: what came in, what is expected, month by month and company by company. */
export function OverviewTab({ report, actions, onNewSale }: { report: FinanceReport; actions: SaleActions; onNewSale: () => void }) {
  const [scenario, setScenario] = useState<Scenario>('sameValue');
  const { totals } = report;
  const moved = totals.sales > 0 || totals.renewal.sameValue > 0 || totals.renewal.sitePrice > 0;
  const late = report.companies.flatMap(company => company.sales).filter(sale => saleStatus(sale, report.today) === 'late');
  const ahead = report.forecast.months.some(month => month.toReceive > 0 || month.renewal.sameValue > 0);

  return <>
    {totals.overdue > 0 && <p className="m-0 flex items-start gap-2 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
      <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      <span>{money(totals.overdue)} em atraso, em {plural(totals.overdueSales, 'venda', 'vendas')}: a data passou e o pagamento não foi marcado como recebido.
        {late.some(sale => sale.origin === 'Direct') && ' Abra a empresa e edite a venda quando o dinheiro entrar.'}
        {late.some(sale => sale.origin === 'Site') && <> As compras por boleto se acertam em <Link className="underline underline-offset-2" to="/platform/pendentes">Pendentes</Link>.</>}</span>
    </p>}
    <FinanceHero report={report} scenario={scenario} />
    {(moved || ahead) && <div className="grid gap-4 xl:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
      <YearChart report={report} scenario={scenario} />
      <ForecastCard onScenario={setScenario} report={report} scenario={scenario} />
    </div>}
    <RenewalsCard report={report} scenario={scenario} />
    {moved
      ? <MonthsTable report={report} scenario={scenario} />
      : <EmptyState action={<Button onClick={onNewSale}><Plus aria-hidden="true" />Registrar venda</Button>}
        description="Registre aqui as vendas feitas por fora do site. As que forem pagas pelo site entram sozinhas, assim que o pagamento for confirmado."
        title={`Nenhuma venda em ${report.year}`} />}
    <CompanyRows actions={actions} report={report} />
  </>;
}
