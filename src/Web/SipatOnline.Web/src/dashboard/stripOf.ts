import { dayAndMonth } from '../trainings/dayOpening';
import { formatDuration } from './companyDashboardData';
import { pluralize } from './dashboardText';
import type { DashboardData } from './useDashboardNumbers';
import type { Standing } from './whereAreThey';

/** The training on screen in one line: where it is today and whose numbers these are. */
export function stripOf({ data, unit, standing, current, watched }: {
  data: DashboardData | null; unit: { name: string } | null; standing: Standing | null; current: object | null | undefined; watched: number;
}): string[] {
  if (!data) return [];
  const { outside } = data;
  const people = data.overview.participantCount;
  const oneTraining = !!(current || standing);
  return [
    unit?.name,
    ...(standing ? daysToday(standing) : []),
    oneTraining ? pluralize(people, 'pessoa recebe', 'pessoas recebem') : pluralize(people, 'pessoa recebe algum treinamento', 'pessoas recebem algum treinamento'),
    outside > 0 ? pluralize(outside, 'com acesso não recebe', 'com acesso não recebem') : people > 0 ? 'Todos os que têm acesso recebem' : null,
    watched > 0 ? `${formatDuration(watched)} assistidos` : null,
  ].filter((part): part is string => !!part);
}

/** Where the days of the training are today. */
function daysToday(standing: Standing): (string | null)[] {
  const openDays = standing.days.filter(day => !day.closed).length;
  const nextOpens = standing.days.find(day => day.closed && day.opensOn)?.opensOn ?? null;
  return [
    standing.phase === 'before' && nextOpens ? `Começa em ${dayAndMonth(nextOpens)}` : null,
    standing.phase === 'running' ? `${openDays} de ${standing.days.length} dias abertos` : null,
    standing.phase === 'running' && nextOpens ? `O próximo abre em ${dayAndMonth(nextOpens)}` : null,
    standing.phase === 'open' && standing.days.length > 1 ? 'Todos os dias abertos' : null,
  ];
}
