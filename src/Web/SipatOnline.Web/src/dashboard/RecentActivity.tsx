import { useMemo } from 'react';
import type { LearningParticipantProgress } from '@/api';
import { activeParticipantsByDay } from './activity';
import { ColumnChart } from './charts';
import { columnPoints, dateLabel } from './columnPoints';
import { activityColor } from './statusColors';

// people coming in: the blue of the reference palette, validated against the status green (it is not a status)

export default function RecentActivity({ participation }: { participation: readonly LearningParticipantProgress[] }) {
  const series = useMemo(() => activeParticipantsByDay(participation, 14), [participation]);
  const today = series.at(-1)?.count ?? 0;
  const week = useMemo(() => new Set(participation
    .filter((row) => row.lastAccessedAt && Date.now() - new Date(row.lastAccessedAt).getTime() < 7 * 86_400_000)
    .map((row) => row.participantId)).size, [participation]);

  return (
    <div className="grid gap-4">
      <div className="grid grid-cols-2 gap-4">
        <div className="grid gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">{today}</strong>
          <span className="text-sm text-muted-foreground">{today === 1 ? 'pessoa assistiu hoje' : 'pessoas assistiram hoje'}</span>
        </div>
        <div className="grid gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">{week}</strong>
          <span className="text-sm text-muted-foreground">nos últimos 7 dias</span>
        </div>
      </div>
      <ColumnChart
        ariaLabel={`Pessoas que assistiram por dia, últimos 14 dias: ${series.map((point) => `${dateLabel(point.date, { day: '2-digit', month: '2-digit' })} ${point.count}`).join(', ')}`}
        color={activityColor}
        height="h-28"
        points={columnPoints(series)}
        unit={(count) => `${count} ${count === 1 ? 'pessoa assistiu' : 'pessoas assistiram'}`}
      />
      {/* the report keeps each person's last access, not every visit: a day already past loses who came back later */}
      <small className="text-xs text-muted-foreground">Cada pessoa conta no último dia em que assistiu.</small>
    </div>
  );
}
