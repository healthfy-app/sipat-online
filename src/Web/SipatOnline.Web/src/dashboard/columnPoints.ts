import type { DatePeople } from './activity';
import type { ColumnPoint } from './charts';
import { parseDateKey } from './companyDashboardData';

export const dateLabel = (key: string, options: Intl.DateTimeFormatOptions) => parseDateKey(key).toLocaleDateString('pt-BR', options);
export const columnPoints = (series: readonly DatePeople[]): ColumnPoint[] => series.map((point) => ({
  key: point.date, count: point.people.size,
  label: dateLabel(point.date, { day: '2-digit', month: '2-digit' }),
  longLabel: dateLabel(point.date, { weekday: 'long', day: '2-digit', month: '2-digit' }),
}));
