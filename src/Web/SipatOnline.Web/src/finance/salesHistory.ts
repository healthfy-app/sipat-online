import type { FinanceCompanyRow, FinanceReport, FinanceSale, EntryRow } from '@/api';
import type { JoinableOrder } from '@/entries/JoinToCompany';
import { finder } from '@/lib/search';
import { cnpjText, phoneText, saleStatus, statusNames, type SaleStatus } from './format';
import { brasiliaDateOf } from '@/access/dates';

/** Where a sale of the history stands: as in the finance, or a purchase on the site still waiting for the payment, or given back. */
export type HistoryStatus = SaleStatus | 'waiting' | 'refunded';

export const historyStatusNames: Record<HistoryStatus, string> = { ...statusNames, waiting: 'Aguardando o pagamento', refunded: 'Devolvido' };

/** One sale, whatever it came from. `direct` is there for one written by hand, the only kind that is changed here. */
export interface HistorySale {
  key: string; day: string; origin: 'Site' | 'Direct'; company: string; value: number; people: number; plan: string | null;
  status: HistoryStatus; number: string | null; note: string | null;
  buyer: { name: string; email: string; phone: string; cnpj: string } | null;
  /** Paid on the site, and nobody created the company's access yet. */
  noAccess: boolean;
  direct: { company: FinanceCompanyRow; sale: FinanceSale } | null;
  /** An order of the site that the operation may join to a company that exists, or that already is another SIPAT of one. */
  order: JoinableOrder | null;
}

const orderStatus: Record<EntryRow['status'], HistoryStatus> = { Pending: 'waiting', Paid: 'received', Active: 'received', Refunded: 'refunded' };

/** The day of an order, and where it stands. One whose company came in before paying is owed, as in the report, by the day its boleto falls due. */
function standing(order: EntryRow, today: string): { day: string; status: HistoryStatus } {
  if (order.status !== 'Pending' || !order.letIn) return { day: brasiliaDateOf(order.paidAt ?? order.createdAt), status: orderStatus[order.status] };
  const day = order.dueOn ?? brasiliaDateOf(order.createdAt);
  return { day, status: saleStatus({ received: false, day }, today) };
}

/**
 * Every sale of the report's year, the newest first. Those of the site come from its orders, which also tell who bought; the
 * one that is not among them comes from the report, without the buyer.
 */
export function salesHistory(report: FinanceReport, orders: EntryRow[]): HistorySale[] {
  const known = new Set(orders.map(order => order.id));
  const written = report.companies.flatMap(company => company.sales.filter(sale => !known.has(sale.id)).map((sale): HistorySale => ({
    key: sale.id, day: sale.day, origin: sale.origin, company: company.name, value: sale.value, people: sale.people, plan: company.plan,
    status: saleStatus(sale, report.today), number: sale.number, note: sale.note, buyer: null, noAccess: false,
    direct: sale.origin === 'Direct' ? { company, sale } : null, order: null,
  })));
  const site = orders.map((order): HistorySale => ({
    key: order.id, ...standing(order, report.today), origin: 'Site', company: order.company, value: order.value, people: order.people, plan: order.plan,
    number: order.number, note: null, noAccess: order.status === 'Paid',
    buyer: { name: order.name, email: order.email, phone: phoneText(order.phone), cnpj: cnpjText(order.cnpj) }, direct: null,
    // a given-back order is over: there is nothing left to join
    order: order.status === 'Refunded' ? null : { id: order.id, number: order.number, company: order.company, companyId: order.companyId, renewal: order.renewal, knownCompany: order.knownCompany },
  })).filter(sale => sale.day.startsWith(`${report.year}-`));
  return [...written, ...site].sort((a, b) => b.day.localeCompare(a.day));
}

export interface HistoryFilter { text: string; origin: '' | HistorySale['origin']; status: '' | HistoryStatus }

/** The sales that match: the text is looked for in the company, the buyer, the order's number, the CNPJ and the note. */
export function filterSales(sales: HistorySale[], { text, origin, status }: HistoryFilter): HistorySale[] {
  const isFound = finder(text);
  return sales.filter(sale => (!origin || sale.origin === origin) && (!status || sale.status === status) &&
    isFound([sale.company, sale.number, sale.note, sale.buyer?.name, sale.buyer?.email, sale.buyer?.cnpj], [sale.buyer?.cnpj]));
}

export type SaleColumn = 'day' | 'company' | 'people' | 'value';

/** The sales in the order of a column; the ones that tie stay as they were, the newest first. */
export function sortSales(sales: HistorySale[], key: SaleColumn, direction: 'ascending' | 'descending'): HistorySale[] {
  const sign = direction === 'ascending' ? 1 : -1;
  return [...sales].sort((a, b) => sign * (key === 'people' || key === 'value' ? a[key] - b[key] : a[key].localeCompare(b[key], 'pt-BR')));
}
