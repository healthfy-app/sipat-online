import { useMemo } from 'react';
import type { FinanceCompanyRow, FinanceReport } from '@/api';
import { DrillPanel, type DrillView, type DrillViews } from '@/drill/DrillPanel';
import type { DrillStep } from '@/drill/drillSteps';
import type { Drill } from '@/drill/useDrill';
import { plural } from '@/lib/format';
import { companyKey } from '../companyKey';
import { money, type Scenario } from '../format';
import type { SaleActions } from '../SaleLines';
import { BuyerList, buyerNumbers, buyersKind, type BuyerNumber } from './BuyerList';
import { CompanyMoney } from './CompanyMoney';
import { moneyGroups } from './moneyGroups';
import { AboutMoney, MoneyList } from './MoneyList';

const companyKind = 'empresa';
/** The way to a company of the report, by its key. */
export const financeCompanyStep = (key: string): DrillStep => ({ kind: companyKind, about: key });

const isBuyerNumber = (word: string): word is BuyerNumber => word in buyerNumbers;
const soldIn = (year: number, { sales, received, toReceive }: FinanceCompanyRow) =>
  (sales.length > 0 ? <><span>{plural(sales.length, 'venda', 'vendas')}</span> · <span>{year}</span> · <span>{money(received + toReceive)}</span></> : `Nenhuma venda em ${year}`);

/**
 * What is behind the numbers of the finance: the sales and the renewals each one adds up, or the companies it is of, and
 * each company with all of its sales, which are changed right there.
 */
export function FinanceDrill({ drill, report, scenario, actions }: { drill: Drill; report: FinanceReport; scenario: Scenario; actions: SaleActions }) {
  const { year, totals, companies } = report;
  const groups = useMemo(() => moneyGroups(report, scenario), [report, scenario]);
  const openCompany = (key: string) => drill.open(financeCompanyStep(key));
  const lists = Object.fromEntries(Object.entries(groups).map(([word, read]) => [word, (month: string): DrillView | null => {
    const group = read(month);
    return group && { title: group.title, description: <AboutMoney group={group} />, body: <MoneyList group={group} onOpen={openCompany} /> };
  }]));
  const views: DrillViews = {
    ...lists,
    [buyersKind]: number => (isBuyerNumber(number) ? {
      title: buyerNumbers[number].title,
      description: <><span>{year}</span> · <span>{plural(totals.companies, 'empresa', 'empresas')}</span> · <span>{plural(totals.people, 'pessoa', 'pessoas')}</span> · <span>{money(totals.received + totals.toReceive)}</span></>,
      body: <BuyerList number={number} onOpen={openCompany} report={report} />,
    } : null),
    [companyKind]: key => {
      const company = companies.find(item => companyKey(item) === key);
      return company ? { title: company.name, named: true, description: soldIn(year, company), body: <CompanyMoney actions={actions} company={company} report={report} /> } : null;
    },
  };
  return <DrillPanel drill={drill} views={views} />;
}
