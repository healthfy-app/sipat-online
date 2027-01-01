import type { FinanceReport, FinanceSale } from '@/api';
import { companyKey } from '../companyKey';
import { saleStatus, type SaleStatus, type Scenario } from '../format';

/** What the numbers of money add up: a sale or, while it is only expected, a renewal. */
export interface MoneyLine {
  id: string; day: string; value: number; people: number; company: string;
  /** Which company of the report it is of (see companyKey). */
  of: string;
  status: SaleStatus | 'renewal';
  /** Where the sale came from; a renewal did not come yet. */
  origin: FinanceSale['origin'] | null;
}

/** Everything the screen adds up: the sales of the year, what is still owed of the other years and the renewals expected. */
export function moneyLines({ companies, forecast, today }: FinanceReport, scenario: Scenario): MoneyLine[] {
  const sales = companies.flatMap(company => [...company.sales, ...company.otherYears].map((sale): MoneyLine => ({
    id: sale.id, day: sale.day, value: sale.value, people: sale.people, company: company.name, of: companyKey(company), status: saleStatus(sale, today), origin: sale.origin,
  })));
  const renewals = forecast.renewals.map((renewal, index): MoneyLine => ({
    id: `renewal-${index}`, day: renewal.day, value: renewal.amount[scenario], people: renewal.people, company: renewal.company, of: renewal.companyId, status: 'renewal', origin: null,
  }));
  return [...sales, ...renewals];
}
