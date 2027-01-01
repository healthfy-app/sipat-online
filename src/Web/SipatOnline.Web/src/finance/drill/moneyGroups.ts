import type { FinanceReport } from '@/api';
import type { DrillStep } from '@/drill/drillSteps';
import { monthNames, type Scenario } from '../format';
import { moneyLines, type MoneyLine } from './moneyLines';

/** What a number of money adds up. `soonest`: it is still to come in, so what comes first is what is first. */
export interface MoneyGroup { title: string; note?: string; period?: string; lines: MoneyLine[]; soonest?: boolean }

interface Money { title: string; adds: (line: MoneyLine) => boolean; soonest?: boolean }
const isSale = (line: MoneyLine) => line.status !== 'renewal';
const isRenewal = (line: MoneyLine) => line.status === 'renewal';
const isOwed = (line: MoneyLine) => line.status === 'due' || line.status === 'late';

/** The numbers of the year on the screen and of each of its months, by their word in the address. */
const ofTheYear = {
  vendas: { title: 'Vendas', adds: isSale },
  recebido: { title: 'Recebido', adds: line => line.status === 'received' },
  'a-receber': { title: 'A receber', adds: isOwed, soonest: true },
  renovacoes: { title: 'Renovações previstas', adds: isRenewal, soonest: true },
  tudo: { title: 'Vendas e renovações', adds: () => true, soonest: true },
} satisfies Record<string, Money>;

/** The numbers of the months ahead, all together and one by one. */
const ofTheMonthsAhead = {
  'a-entrar': { title: 'A entrar', adds: line => line.status !== 'received' },
  'a-entrar-de-vendas': { title: 'A entrar do que já foi vendido', adds: isOwed },
  'a-entrar-de-renovacoes': { title: 'A entrar de renovações', adds: isRenewal },
} satisfies Record<string, Money>;

/** The way to a number of the year, or of one of its months (1 to 12). */
export const yearStep = (number: keyof typeof ofTheYear, month?: number): DrillStep => ({ kind: number, about: month === undefined ? undefined : String(month) });
/** The way to a number of the months ahead, or of one of them (2027-03). */
export const aheadStep = (number: keyof typeof ofTheMonthsAhead, month?: string): DrillStep => ({ kind: number, about: month });
export const lateStep: DrillStep = { kind: 'em-atraso' };

export const monthKey = (year: number, month: number) => `${year}-${String(month).padStart(2, '0')}`;
const monthName = (key: string) => `${monthNames[Number(key.slice(5)) - 1]} de ${key.slice(0, 4)}`;

/**
 * What each number of money of the page adds up, by its word in the address and by the month it is of. The number and the
 * list are of the same sales and renewals, so one always says what the other does.
 */
export function moneyGroups(report: FinanceReport, scenario: Scenario): Record<string, (month: string) => MoneyGroup | null> {
  const lines = moneyLines(report, scenario);
  const monthOf = (line: MoneyLine) => line.day.slice(0, 7);
  const inYear = ({ adds, ...said }: Money) => (month: string): MoneyGroup | null => {
    if (month && !monthNames[Number(month) - 1]) return null;
    const start = month ? monthKey(report.year, Number(month)) : String(report.year);
    return { ...said, period: month ? monthName(start) : start, lines: lines.filter(line => adds(line) && line.day.startsWith(start)) };
  };
  const months = report.forecast.months.map(month => monthKey(month.year, month.month));
  // what is late is still to come in: it counts in the month we are in
  const comesIn = (line: MoneyLine) => (monthOf(line) < months[0] ? months[0] : monthOf(line));
  const ahead = ({ adds, ...said }: Money) => (month: string): MoneyGroup | null => (month && !months.includes(month) ? null : {
    ...said, soonest: true, period: month ? monthName(month) : 'Próximos 12 meses',
    lines: lines.filter(line => adds(line) && (month ? comesIn(line) === month : months.includes(comesIn(line)))),
  });
  const each = (numbers: Record<string, Money>, group: (money: Money) => (month: string) => MoneyGroup | null) =>
    Object.fromEntries(Object.entries(numbers).map(([word, money]) => [word, group(money)]));
  return {
    ...each(ofTheYear, inYear),
    ...each(ofTheMonthsAhead, ahead),
    [lateStep.kind]: () => ({ title: 'Em atraso', note: 'A data passou e o pagamento não foi marcado como recebido', soonest: true, lines: lines.filter(line => line.status === 'late') }),
  };
}
