import type { CompanyPlan } from './plans';
import { json, request, requestJson } from './http';

// ---------- Financeiro da operação ----------

/** What a renewal may bring, in the two ways of guessing it: the value paid last time, or the site's table. */
export interface RenewalAmount { sameValue: number; sitePrice: number }

/** The year in numbers. `overdue` is of every year; `people` adds each company's biggest sale. */
export interface FinanceTotals {
  received: number; toReceive: number; overdue: number; overdueSales: number;
  sales: number; siteSales: number; companies: number; people: number; previousReceived: number; renewal: RenewalAmount;
}

export interface FinanceMonth { month: number; sales: number; people: number; received: number; toReceive: number; renewal: RenewalAmount }

export interface ForecastMonth { year: number; month: number; toReceive: number; renewal: RenewalAmount }

/** A company expected to buy again; `day` is yyyy-MM-dd. */
export interface ExpectedRenewal { companyId: string; company: string; day: string; people: number; amount: RenewalAmount }

/** A sale: by hand ("Direct", which the operation may change) or paid on the site ("Site", with the order's number). */
export interface FinanceSale {
  id: string; origin: 'Direct' | 'Site'; day: string; value: number; people: number; received: boolean; note: string | null; number: string | null;
}

/** A company in the year. Without `id`, the sale's company is gone or has no portal yet. `otherYears`: what it still owes of other years, which none of its numbers counts. */
export interface FinanceCompanyRow {
  id: string | null; name: string; plan: CompanyPlan | null; isActive: boolean;
  people: number; received: number; toReceive: number; sitePrice: number | null; sales: FinanceSale[]; otherYears: FinanceSale[];
}

/** A bracket of the site's table: up to `top` people, and what each plan asks. */
export interface PriceBracket { top: number; values: Record<CompanyPlan, number> }

/** The operation's finance for a year. `today` is Brasília's (yyyy-MM-dd): the page never does the calendar itself. */
export interface FinanceReport {
  year: number; years: number[]; today: string; totals: FinanceTotals; months: FinanceMonth[];
  /** The month we are in and the twelve after it; the renewals are the ones of these months and of the year, the nearest first. */
  forecast: { months: ForecastMonth[]; renewals: ExpectedRenewal[] };
  companies: FinanceCompanyRow[]; prices: PriceBracket[];
}

export interface DirectSaleData { companyId: string; value: number; people: number; day: string; received: boolean; note: string | null }

export const getFinanceReport = (year?: number) => requestJson<FinanceReport>(`/api/platform/finance${year ? `?year=${year}` : ''}`);

export const registerDirectSale = (sale: DirectSaleData) => requestJson<{ id: string }>('/api/platform/finance/sales', json('POST', sale));

export async function changeDirectSale(id: string, sale: DirectSaleData): Promise<void> {
  await request(`/api/platform/finance/sales/${id}`, json('PUT', sale));
}

export async function removeDirectSale(id: string): Promise<void> {
  await request(`/api/platform/finance/sales/${id}`, { method: 'DELETE' });
}
