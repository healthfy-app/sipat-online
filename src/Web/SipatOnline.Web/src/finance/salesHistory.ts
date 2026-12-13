import type { FinanceCompanyRow, FinanceReport, FinanceSale, SiteOrderRow } from '@/api';
import { cnpjText, dayOf, phoneText, saleStatus, statusNames, type SaleStatus } from './format';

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
}

const orderStatus: Record<SiteOrderRow['status'], HistoryStatus> = { Pending: 'waiting', Paid: 'received', Active: 'received', Refunded: 'refunded' };

/**
 * Every sale of the report's year, the newest first. Those of the site come from its orders, which also tell who bought; the
 * orders are only the latest, so a paid one that is not among them comes from the report, without the buyer.
 */
export function salesHistory(report: FinanceReport, orders: SiteOrderRow[]): HistorySale[] {
  const known = new Set(orders.map(order => order.id));
  const written = report.companies.flatMap(company => company.sales.filter(sale => !known.has(sale.id)).map((sale): HistorySale => ({
    key: sale.id, day: sale.day, origin: sale.origin, company: company.name, value: sale.value, people: sale.people, plan: company.plan,
    status: saleStatus(sale, report.today), number: sale.number, note: sale.note, buyer: null, noAccess: false,
    direct: sale.origin === 'Direct' ? { company, sale } : null,
  })));
  const site = orders.map((order): HistorySale => ({
    key: order.id, day: dayOf(order.paidAt ?? order.createdAt), origin: 'Site', company: order.company, value: order.value, people: order.people, plan: order.plan,
    status: orderStatus[order.status], number: order.number, note: null, noAccess: order.status === 'Paid',
    buyer: { name: order.name, email: order.email, phone: phoneText(order.phone), cnpj: cnpjText(order.cnpj) }, direct: null,
  })).filter(sale => sale.day.startsWith(`${report.year}-`));
  return [...written, ...site].sort((a, b) => b.day.localeCompare(a.day));
}

export interface HistoryFilter { text: string; origin: '' | HistorySale['origin']; status: '' | HistoryStatus }

const plain = (text: string) => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

/** The sales that match: the text is looked for in the company, the buyer, the order's number, the CNPJ and the note. */
export function filterSales(sales: HistorySale[], { text, origin, status }: HistoryFilter): HistorySale[] {
  const wanted = plain(text.trim());
  // a CNPJ is found with its dots or without them
  const digits = /^[\d./-]{3,}$/.test(wanted) ? wanted.replace(/\D/g, '') : '';
  return sales.filter(sale => (!origin || sale.origin === origin) && (!status || sale.status === status) &&
    (!wanted || plain([sale.company, sale.number, sale.note, sale.buyer?.name, sale.buyer?.email, sale.buyer?.cnpj].filter(Boolean).join(' ')).includes(wanted) ||
      (digits !== '' && (sale.buyer?.cnpj.replace(/\D/g, '').includes(digits) ?? false))));
}
