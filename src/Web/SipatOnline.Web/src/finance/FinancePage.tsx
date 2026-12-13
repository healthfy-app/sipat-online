import { Plus, TriangleAlert } from 'lucide-react';
import { lazy, Suspense, useCallback, useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getFinanceReport, getPaymentAccount, type FinanceCompanyRow, type FinanceReport, type FinanceSale, type PaymentAccount } from '@/api';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { Page, PageHeader } from '@/components/ui/page';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { OverviewTab } from './OverviewTab';
import { PaymentAccountTab } from './PaymentAccountTab';
import { QuoteRequestsTab } from './QuoteRequestsTab';
import { RemoveSaleDialog, SaleDialog, type SaleTarget } from './SaleDialog';
import { SalesTab } from './SalesTab';

// the map brings the outline of every state: it is only read by who opens its tab
const MapTab = lazy(() => import('./map/MapTab').then(module => ({ default: module.MapTab })));

const tabs = { resumo: 'Resumo', vendas: 'Vendas', orcamentos: 'Orçamentos', mapa: 'Mapa', recebimento: 'Recebimento' } as const;
type Tab = keyof typeof tabs;
const isTab = (value: string | null): value is Tab => value !== null && value in tabs;

/**
 * The operation's finance, in one place: the year, every sale (paid on the site or written by hand), the quotes asked on
 * the site, the map of where the companies are and the account that receives its payments. The tab is in the address, so each one can be linked to.
 */
export default function FinancePage() {
  const [params, setParams] = useSearchParams();
  const asked = params.get('aba');
  const tab = isTab(asked) ? asked : 'resumo';
  const [year, setYear] = useState<number>();
  const [report, setReport] = useState<FinanceReport | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [writing, setWriting] = useState<SaleTarget | null>(null);
  const [removing, setRemoving] = useState<{ company: FinanceCompanyRow; sale: FinanceSale } | null>(null);
  const [account, setAccount] = useState<PaymentAccount | null>(null);
  const [accountError, setAccountError] = useState('');

  // only the last question counts: a year chosen while the numbers were being read again is the one that stays
  const asking = useRef(0);
  const load = useCallback(() => {
    const turn = ++asking.current;
    setError('');
    getFinanceReport(year).then(
      loaded => { if (turn === asking.current) setReport(loaded); },
      (failure: unknown) => { if (turn === asking.current) setError(getErrorMessage(failure)); });
  }, [year]);
  useEffect(() => { load(); return () => { asking.current++; }; }, [load]);

  // read with the page, since a gateway that stopped has to be seen from any tab, and again when its own tab opens
  const atAccount = tab === 'recebimento';
  useEffect(() => {
    let current = true;
    getPaymentAccount().then(
      loaded => { if (current) { setAccount(loaded); setAccountError(''); } },
      (failure: unknown) => { if (current) setAccountError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [atAccount]);

  const open = (next: string) => { setNotice(''); setParams(next === 'resumo' ? {} : { aba: next }, { replace: true }); };
  /** After a sale was written, changed or taken away: the dialog closes and the numbers are read again. */
  const changed = (message: string) => { setWriting(null); setRemoving(null); setNotice(message); load(); };
  const newSale = () => setWriting({ company: null, sale: null });
  const actions = {
    onRegister: (company: FinanceCompanyRow) => setWriting({ company, sale: null }),
    onEdit: (company: FinanceCompanyRow, sale: FinanceSale) => setWriting({ company, sale }),
    onRemove: (company: FinanceCompanyRow, sale: FinanceSale) => setRemoving({ company, sale }),
  };
  const yearly = tab === 'resumo' || tab === 'vendas';

  return (
    <Page>
      <PageHeader
        actions={yearly && report && <>
          <Field htmlFor="finance-year" label="Ano">
            <NativeSelect id="finance-year" onChange={event => setYear(Number(event.target.value))} value={report.year}>
              {report.years.map(item => <option key={item} value={item}>{item}</option>)}
            </NativeSelect>
          </Field>
          <Button className="self-end" onClick={newSale}><Plus aria-hidden="true" />Registrar venda</Button>
        </>}
        description="As vendas, pelo site ou por fora, os orçamentos pedidos, o mapa das empresas e a conta que recebe os pagamentos."
        eyebrow="OPERAÇÃO"
        title="Gestor financeiro"
      />
      {account?.connected && account.failing && tab !== 'recebimento' && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
        <p className="m-0 flex items-center gap-2 text-sm font-medium text-destructive"><TriangleAlert aria-hidden="true" className="size-4 shrink-0" />O pagamento pelo site está com falha.</p>
        <Button onClick={() => open('recebimento')} size="sm" variant="outline">Ver o recebimento</Button>
      </div>}
      {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}

      <Tabs onValueChange={open} value={tab}>
        <TabsList aria-label="Gestor financeiro">
          {(Object.keys(tabs) as Tab[]).map(key => <TabsTrigger key={key} value={key}>{tabs[key]}</TabsTrigger>)}
        </TabsList>
        {yearly && error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
          <p className="m-0 text-sm font-medium text-destructive">{error}</p>
          <Button onClick={load} size="sm" variant="outline">Tentar novamente</Button>
        </div>}
        {yearly && !report && !error && <LoadingState className="list-state">Carregando o financeiro...</LoadingState>}
        {report && <>
          <TabsContent value="resumo"><OverviewTab actions={actions} onNewSale={newSale} report={report} /></TabsContent>
          <TabsContent value="vendas"><SalesTab actions={actions} report={report} /></TabsContent>
        </>}
        <TabsContent value="orcamentos"><QuoteRequestsTab /></TabsContent>
        <TabsContent value="mapa">{tab === 'mapa' && <Suspense fallback={<LoadingState className="list-state">Carregando o mapa...</LoadingState>}><MapTab /></Suspense>}</TabsContent>
        <TabsContent value="recebimento"><PaymentAccountTab account={account} error={accountError} onChange={setAccount} /></TabsContent>
      </Tabs>

      {report && writing && <SaleDialog onClose={() => setWriting(null)} onSaved={changed} report={report} target={writing} />}
      {removing && <RemoveSaleDialog company={removing.company} onClose={() => setRemoving(null)} onRemoved={changed} sale={removing.sale} />}
    </Page>
  );
}
