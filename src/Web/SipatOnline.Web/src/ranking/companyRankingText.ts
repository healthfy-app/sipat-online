import type { RankingPeriod } from '@/api';

/** The periods the company looks at, by the name the page gives them. */
export const periods: { value: RankingPeriod; label: string }[] = [
  { value: 'all', label: 'Todo o período' }, { value: 'week', label: 'Últimos 7 dias' }, { value: 'today', label: 'Hoje' },
];
export const periodName = (period: RankingPeriod = 'all') => periods.find(item => item.value === period)?.label;

export const percent = (part: number, total: number) => (total > 0 ? Math.round(part / total * 100) : 0);
