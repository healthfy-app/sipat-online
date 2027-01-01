import type { FinanceMonth, FinanceReport, FinanceSale } from '@/api';

const none = { sameValue: 0, sitePrice: 0 };
const months = (over: Partial<FinanceMonth>[]) => Array.from({ length: 12 }, (_, index): FinanceMonth =>
  ({ month: index + 1, sales: 0, people: 0, received: 0, toReceive: 0, renewal: none, ...over.find(item => item.month === index + 1) }));

/** A year with one company that bought twice (by hand and on the site) and one that bought nothing. */
export const financeReport = (): FinanceReport => ({
  year: 2026, years: [2027, 2026], today: '2026-12-12',
  totals: { received: 3900, toReceive: 0, overdue: 0, overdueSales: 0, sales: 2, siteSales: 1, companies: 1, people: 150, previousReceived: 0, renewal: none },
  months: months([{ month: 3, sales: 1, people: 150, received: 3000 }, { month: 11, sales: 1, people: 40, received: 900 }]),
  forecast: {
    months: [{ year: 2026, month: 12, toReceive: 0, renewal: none }, { year: 2027, month: 3, toReceive: 0, renewal: { sameValue: 3000, sitePrice: 600 } }],
    renewals: [{ companyId: 'a', company: 'Aurora', day: '2027-03-02', people: 150, amount: { sameValue: 3000, sitePrice: 600 } }],
  },
  companies: [
    { id: 'a', name: 'Aurora', plan: 'Prata', isActive: true, people: 150, received: 3900, toReceive: 0, sitePrice: 600, sales: [
      { id: 's1', origin: 'Direct', day: '2026-03-02', value: 3000, people: 150, received: true, note: 'Fechada por telefone', number: null },
      { id: 's2', origin: 'Site', day: '2026-11-20', value: 900, people: 40, received: true, note: null, number: '2026-000007' },
    ], otherYears: [] },
    { id: 'b', name: 'Boreal', plan: 'Ouro', isActive: true, people: 0, received: 0, toReceive: 0, sitePrice: null, sales: [], otherYears: [] },
  ],
  prices: [{ top: 150, values: { Bronze: 500, Prata: 600, Ouro: 700, Diamante: 800 } }],
});

/** The same year with what is owed: Boreal's sale of last year, which is late, and the one it pays next year; Aurora's, of this month. */
export function financeReportWithDebts(): FinanceReport {
  const owed = (id: string, day: string, value: number): FinanceSale => ({ id, origin: 'Direct', day, value, people: 60, received: false, note: null, number: null });
  const report = financeReport();
  const [aurora, boreal] = report.companies;
  return {
    ...report,
    totals: { ...report.totals, toReceive: 700, sales: 3, overdue: 500, overdueSales: 1 },
    months: report.months.map(month => (month.month === 12 ? { ...month, sales: 1, people: 60, toReceive: 700 } : month)),
    forecast: { ...report.forecast, months: [{ year: 2026, month: 12, toReceive: 1200, renewal: none }, { year: 2027, month: 3, toReceive: 400, renewal: { sameValue: 3000, sitePrice: 600 } }] },
    companies: [
      { ...aurora, toReceive: 700, sales: [owed('s3', '2026-12-28', 700), ...aurora.sales] },
      { ...boreal, otherYears: [owed('b2', '2027-03-10', 400), owed('b1', '2025-10-01', 500)] },
    ],
  };
}
