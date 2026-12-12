import { Download, Plus, TriangleAlert } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { getFinanceReport, type FinanceCompanyRow, type FinanceReport, type FinanceSale } from '@/api';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { CompanyRows } from './CompanyRows';
import { downloadSales } from './exportSheet';
import { FinanceHero } from './FinanceHero';
import { ForecastCard } from './ForecastCard';
import { money, plural, type Scenario } from './format';
import { MonthsTable } from './MonthsTable';
import { RemoveSaleDialog, SaleDialog, type SaleTarget } from './SaleDialog';
import { YearChart } from './YearChart';

/**
 * The operation's finance: what every company paid, on the site or outside it, month by month, and what to expect
 * from here on. The sales made outside the site are written down, changed and taken away here; the ones paid on the
 * site come in by themselves.
 */
export default function FinancePage() {
  const [year, setYear] = useState<number>();
  const [report, setReport] = useState<FinanceReport | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [scenario, setScenario] = useState<Scenario>('sameValue');
  const [writing, setWriting] = useState<SaleTarget | null>(null);
  const [removing, setRemoving] = useState<{ company: FinanceCompanyRow; sale: FinanceSale } | null>(null);

  const load = useCallback(() => {
    let current = true;
    setError('');
    getFinanceReport(year).then(
      loaded => { if (current) setReport(loaded); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [year]);
  useEffect(() => load(), [load]);

  /** After a sale was written, changed or taken away: the dialog closes and the numbers are read again. */
  const changed = (message: string) => { setWriting(null); setRemoving(null); setNotice(message); load(); };
  const actions = {
    onRegister: (company: FinanceCompanyRow) => setWriting({ company, sale: null }),
    onEdit: (company: FinanceCompanyRow, sale: FinanceSale) => setWriting({ company, sale }),
    onRemove: (company: FinanceCompanyRow, sale: FinanceSale) => setRemoving({ company, sale }),
  };
  const totals = report?.totals;
  const moved = totals ? totals.sales > 0 || totals.renewal.sameValue > 0 || totals.renewal.sitePrice > 0 : false;
  const ahead = report ? report.forecast.months.some(month => month.toReceive > 0 || month.renewal.sameValue > 0) : false;

  return (
    <Page>
      <PageHeader
        actions={report && <>
          <Field className="min-w-28" htmlFor="finance-year" label="Ano">
            <NativeSelect id="finance-year" onChange={event => { setYear(Number(event.target.value)); setNotice(''); }} value={year ?? report.year}>
              {report.years.map(item => <option key={item} value={item}>{item}</option>)}
            </NativeSelect>
          </Field>
          <Button className="self-end" disabled={!totals || totals.sales === 0} onClick={() => setNotice(`Planilha baixada com ${plural(downloadSales(report), 'venda', 'vendas')} de ${report.year}.`)} variant="outline">
            <Download aria-hidden="true" />Exportar
          </Button>
          <Button className="self-end" onClick={() => setWriting({ company: null, sale: null })}><Plus aria-hidden="true" />Registrar venda</Button>
        </>}
        description="O que cada empresa pagou, pelo site ou por fora, mês a mês, e o que esperar daqui para a frente."
        eyebrow="OPERAÇÃO"
        title="Financeiro"
      />

      {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
      {error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
        <p className="m-0 text-sm font-medium text-destructive">{error}</p>
        <Button onClick={load} size="sm" variant="outline">Tentar novamente</Button>
      </div>}
      {!report && !error && <LoadingState className="list-state">Carregando o financeiro...</LoadingState>}

      {report && totals && <>
        {totals.overdue > 0 && <p className="m-0 flex items-start gap-2 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
          <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
          <span>{money(totals.overdue)} em atraso, em {plural(totals.overdueSales, 'venda', 'vendas')}: a data passou e o pagamento não foi marcado como recebido. Abra a empresa e edite a venda quando o dinheiro entrar.</span>
        </p>}
        <FinanceHero report={report} scenario={scenario} />
        {(moved || ahead) && <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
          <YearChart report={report} scenario={scenario} />
          <ForecastCard onScenario={setScenario} report={report} scenario={scenario} />
        </div>}
        {moved
          ? <MonthsTable report={report} scenario={scenario} />
          : <EmptyState action={<Button onClick={() => setWriting({ company: null, sale: null })}><Plus aria-hidden="true" />Registrar venda</Button>}
            description="Registre aqui as vendas feitas por fora do site. As que forem pagas pelo site entram sozinhas, assim que o pagamento for confirmado."
            title={`Nenhuma venda em ${report.year}`} />}
        <CompanyRows actions={actions} report={report} />
      </>}

      {report && writing && <SaleDialog onClose={() => setWriting(null)} onSaved={changed} report={report} target={writing} />}
      {removing && <RemoveSaleDialog company={removing.company} onClose={() => setRemoving(null)} onRemoved={changed} sale={removing.sale} />}
    </Page>
  );
}
