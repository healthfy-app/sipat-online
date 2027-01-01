import { EmptyState } from '@/components/ui/page';
import { DrillNumber } from '@/drill/DrillNumber';
import type { DatePeople } from './activity';
import { ColumnChart } from './charts';
import { columnPoints, dateLabel } from './columnPoints';
import { dateKey } from './drill/peopleGroups';
import { statusColors } from './statusColors';

/** Série única "concluído": mesma cor do status Concluiu, para as duas leituras baterem. */
const COMPLETION_COLOR = statusColors.completed;

/** Who finished a day of training, date by date. `people` are all of them, each once even with days finished on several dates. */
export default function CompletionTimeline({ series, people, onOpen }: { series: readonly DatePeople[]; people: ReadonlySet<string>; onOpen: (key: string) => void }) {
  if (series.length === 0) {
    return (
      <EmptyState
        className="py-8"
        description="Assim que alguém concluir um dia de treinamento, as conclusões aparecem aqui por data."
        title="Nenhuma conclusão ainda"
      />
    );
  }

  const points = columnPoints(series);
  const peak = points.reduce((best, point) => (point.count > best.count ? point : best), points[0]);

  return (
    <div className="grid gap-4">
      <div className="grid gap-1">
        <strong className="text-4xl font-semibold tracking-tight"><DrillNumber className="text-foreground" onOpen={() => onOpen('concluiram-algum-dia')} value={people.size} /></strong>
        <span className="text-sm text-muted-foreground">
          {people.size === 1 ? 'pessoa concluiu' : 'pessoas concluíram'} algum dia · pico em {dateLabel(peak.key, { weekday: 'short', day: '2-digit', month: '2-digit' })} ({peak.count})
        </span>
      </div>
      <ColumnChart
        ariaLabel={`Pessoas que concluíram um dia, por data: ${points.map((point) => `${point.label} ${point.count}`).join(', ')}`}
        color={COMPLETION_COLOR}
        onOpen={date => onOpen(dateKey(date, 'concluiram'))}
        points={points}
        unit={(count) => `${count} ${count === 1 ? 'pessoa concluiu um dia' : 'pessoas concluíram um dia'}`}
      />
    </div>
  );
}
