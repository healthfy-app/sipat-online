import { describe, expect, it } from 'vitest';
import { financeReportWithDebts } from '@/test/financeReport';
import { moneyGroups } from './moneyGroups';

const report = financeReportWithDebts();
const groups = moneyGroups(report, 'sameValue');
const lines = (word: string, month = '') => groups[word](month)?.lines ?? [];
const sum = (word: string, month?: string) => lines(word, month).reduce((total, line) => total + line.value, 0);

describe('what the numbers of money of the finance add up', () => {
  it('says again each number of the year and of its months', () => {
    const { totals, months } = report;
    expect([sum('recebido'), sum('a-receber'), lines('vendas').length, sum('renovacoes')]).toEqual([totals.received, totals.toReceive, totals.sales, totals.renewal.sameValue]);
    for (const month of months) {
      const word = String(month.month);
      expect([lines('vendas', word).length, sum('recebido', word), sum('a-receber', word), sum('tudo', word)]).toEqual([month.sales, month.received, month.toReceive, month.received + month.toReceive]);
    }
  });

  it('counts what is late, of whatever year, in the month we are in, and in no number of the year', () => {
    const [now, march] = report.forecast.months;
    expect(lines('em-atraso').map(line => line.id)).toEqual(['b1']);
    expect([sum('a-entrar', '2026-12'), sum('a-entrar', '2027-03')]).toEqual([now.toReceive, march.toReceive + march.renewal.sameValue]);
    expect([sum('a-entrar-de-vendas'), sum('a-entrar-de-renovacoes')]).toEqual([now.toReceive + march.toReceive, march.renewal.sameValue]);
    expect(sum('a-entrar')).toBe(sum('a-entrar-de-vendas') + sum('a-entrar-de-renovacoes'));
  });

  it('knows no month but the ones on the page', () => {
    expect(groups.vendas('13')).toBeNull();
    expect(groups['a-entrar']('2028-01')).toBeNull();
  });
});
