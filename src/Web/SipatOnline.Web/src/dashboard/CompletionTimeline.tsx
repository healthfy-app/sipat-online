import { useMemo } from 'react';
import type { LearningParticipantProgress } from '@/api';
import { EmptyState } from '@/components/ui/page';
import { ColumnChart } from './charts';
import { columnPoints, dateLabel } from './columnPoints';
import { completionsByDate, peopleWithCompletions } from './companyDashboardData';
import { statusColors } from './statusColors';

/** Série única "concluído": mesma cor do status Concluiu, para as duas leituras baterem. */
const COMPLETION_COLOR = statusColors.completed;

export default function CompletionTimeline({ participation }: { participation: readonly LearningParticipantProgress[] }) {
  const [series, people] = useMemo(() => [completionsByDate(participation), peopleWithCompletions(participation)] as const, [participation]);

  if (series.length === 0) {
    return (
      <EmptyState
        className="py-8"
        description="Assim que alguém concluir um dia de treinamento, as conclusões aparecem aqui por data."
        title="Nenhuma conclusão ainda"
      />
    );
  }

  const total = people; // cada pessoa conta uma vez, mesmo que conclua dias em datas diferentes
  const peak = series.reduce((best, point) => (point.count > best.count ? point : best), series[0]);

  return (
    <div className="grid gap-4">
      <div className="grid gap-1">
        <strong className="text-4xl font-semibold tracking-tight">{total.toLocaleString('pt-BR')}</strong>
        <span className="text-sm text-muted-foreground">
          {people === 1 ? 'pessoa concluiu' : 'pessoas concluíram'} algum dia · pico em {dateLabel(peak.date, { weekday: 'short', day: '2-digit', month: '2-digit' })} ({peak.count})
        </span>
      </div>
      <ColumnChart
        ariaLabel={`Pessoas que concluíram um dia, por data: ${series.map((point) => `${dateLabel(point.date, { day: '2-digit', month: '2-digit' })} ${point.count}`).join(', ')}`}
        color={COMPLETION_COLOR}
        points={columnPoints(series)}
        unit={(count) => `${count} ${count === 1 ? 'pessoa concluiu um dia' : 'pessoas concluíram um dia'}`}
      />
    </div>
  );
}
