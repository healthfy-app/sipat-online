import type { CompanyPlan, PriceBracket } from '@/api';

export const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

/** The day and the hour in Brasília, as the operation reads them. */
export const when = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: 'America/Sao_Paulo' });

/** 98.765.432/0001-98 from the digits; whatever is not a CNPJ stays as it came. */
export const cnpjText = (digits: string) => digits.replace(/^(\w{2})(\w{3})(\w{3})(\w{4})(\d{2})$/, '$1.$2.$3/$4-$5');

/** (11) 98888-7777 from the digits. */
export const phoneText = (digits: string) => digits.replace(/^(\d{2})(\d{4,5})(\d{4})$/, '($1) $2-$3');

const brasiliaDay = new Intl.DateTimeFormat('en-CA', { year: 'numeric', month: '2-digit', day: '2-digit', timeZone: 'America/Sao_Paulo' });

/** The day in Brasília of a moment, as yyyy-MM-dd. */
export const dayOf = (moment: string) => brasiliaDay.format(new Date(moment));

/** Which guess of a renewal the screen shows: the value paid last time, or the site's table. */
export type Scenario = 'sameValue' | 'sitePrice';

/** Reais without the cents, for the axes and the small places. */
export const roundMoney = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', maximumFractionDigits: 0 });

/** A count of cents as money: the numbers that run up count in cents, so none is lost on the way. */
export const centsAsMoney = (cents: number) => (cents / 100).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

export const whole = (value: number) => value.toLocaleString('pt-BR');

export const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;

export const shortMonths = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez'];

export const monthNames = ['janeiro', 'fevereiro', 'março', 'abril', 'maio', 'junho', 'julho', 'agosto', 'setembro', 'outubro', 'novembro', 'dezembro'];

/** 2026-12-05 as 05/12/2026, without a Date: the day is Brasília's and the browser may be anywhere. */
export const dayText = (day: string) => `${day.slice(8, 10)}/${day.slice(5, 7)}/${day.slice(0, 4)}`;

/** dez/27 */
export const monthText = (year: number, month: number) => `${shortMonths[month - 1]}/${String(year).slice(2)}`;

export const perPerson = (value: number, people: number) => (people > 0 ? value / people : null);

/** What the site's table asks for these people on this plan; null with no plan, no people, or above the table. */
export function sitePriceOf(prices: PriceBracket[], plan: CompanyPlan | null, people: number): { top: number; value: number } | null {
  if (!plan || !Number.isInteger(people) || people < 1) return null;
  const bracket = prices.find(item => people <= item.top);
  return bracket ? { top: bracket.top, value: bracket.values[plan] } : null;
}

/**
 * The value someone typed, as a number: "3.000,00", "3000,5", "R$ 1.250" and "3000.50" all count. A dot is the thousands
 * mark when there is a comma or when it is followed by three digits. Null for what is no value, no more than zero or has
 * more than two decimals.
 */
export function parseMoney(text: string): number | null {
  const typed = text.replace(/R\$|\s/g, '');
  if (!/^\d[\d.]*(,\d*)?$/.test(typed)) return null;
  const plain = typed.includes(',') || /^\d{1,3}(\.\d{3})+$/.test(typed) ? typed.replaceAll('.', '').replace(',', '.') : typed;
  if (!/^\d+(\.\d{0,2})?$/.test(plain)) return null;
  const value = Number(plain);
  return Number.isFinite(value) && value > 0 ? value : null;
}

/** A value as the field of the dialog holds it: 3000,00 */
export const moneyField = (value: number) => value.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2, useGrouping: false });

/** Where a sale stands: it came in, it is due, or its day went by and it was not marked as received. */
export type SaleStatus = 'received' | 'due' | 'late';

/** Days are yyyy-MM-dd, so comparing the texts compares the days. */
export const saleStatus = (sale: { received: boolean; day: string }, today: string): SaleStatus => (sale.received ? 'received' : sale.day < today ? 'late' : 'due');

export const statusNames: Record<SaleStatus, string> = { received: 'Recebido', due: 'A receber', late: 'Em atraso' };
