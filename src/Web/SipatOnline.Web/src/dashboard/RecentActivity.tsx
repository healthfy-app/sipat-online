import { DrillNumber } from '@/drill/DrillNumber';
import type { DatePeople } from './activity';
import { ColumnChart } from './charts';
import { columnPoints } from './columnPoints';
import { dateKey } from './drill/peopleGroups';
import { activityColor } from './statusColors';

/** Who came in on each of the last days, today at the end of `series`, and `week`, who did in the last seven. */
export default function RecentActivity({ series, week, onOpen }: { series: readonly DatePeople[]; week: ReadonlySet<string>; onOpen: (key: string) => void }) {
  const points = columnPoints(series);
  const today = points.at(-1);

  return (
    <div className="grid gap-4">
      <div className="grid grid-cols-2 gap-4">
        <div className="grid justify-items-start gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">
            <DrillNumber className="text-foreground" onOpen={() => today && onOpen(dateKey(today.key, 'assistiram'))} value={today?.count ?? 0} />
          </strong>
          <span className="text-sm text-muted-foreground">{today?.count === 1 ? 'pessoa assistiu hoje' : 'pessoas assistiram hoje'}</span>
        </div>
        <div className="grid justify-items-start gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums"><DrillNumber className="text-foreground" onOpen={() => onOpen('assistiram-em-7-dias')} value={week.size} /></strong>
          <span className="text-sm text-muted-foreground">nos últimos 7 dias</span>
        </div>
      </div>
      <ColumnChart
        ariaLabel={`Pessoas que assistiram por dia, últimos 14 dias: ${points.map((point) => `${point.label} ${point.count}`).join(', ')}`}
        color={activityColor}
        height="h-28"
        onOpen={date => onOpen(dateKey(date, 'assistiram'))}
        points={points}
        unit={(count) => `${count} ${count === 1 ? 'pessoa assistiu' : 'pessoas assistiram'}`}
      />
      {/* the report keeps each person's last access, not every visit: a day already past loses who came back later */}
      <small className="text-xs text-muted-foreground">Cada pessoa conta no último dia em que assistiu.</small>
    </div>
  );
}
