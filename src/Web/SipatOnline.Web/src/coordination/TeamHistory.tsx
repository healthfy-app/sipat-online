import type { TeamEvent } from '@/api';
import { brasiliaMoment } from '@/lib/format';
import { TeamSection, teamList } from './TeamSection';

/** One line of what was given and taken, as it is told. */
const eventText = ({ what, by, whose, unit }: TeamEvent): string => ({
  'unit.given': `${by} delegou ${unit} a ${whose}`,
  'unit.removed': `${by} retirou ${unit} de ${whose}`,
  'admin.given': `${by} deu a administração a ${whose}`,
  'admin.removed': `${by} tirou a administração de ${whose}`,
})[what];

/** What was given and taken. */
export function TeamHistory({ history }: { history: TeamEvent[] }) {
  return <TeamSection hint="· o que foi dado e retirado" title="Histórico">
    {history.length === 0
      ? <p className="m-0 text-sm text-muted-foreground">Nada foi mudado ainda.</p>
      : <ul className={`${teamList} max-h-80 overflow-y-auto`}>
        {history.map((event, index) => <li className="flex flex-wrap gap-x-3 gap-y-0.5 px-4 py-2 text-sm" key={`${event.at}-${index}`}>
          <time className="shrink-0 tabular-nums text-muted-foreground" dateTime={event.at}>{brasiliaMoment(event.at)}</time>
          <span className="min-w-0">{eventText(event)}</span>
        </li>)}
      </ul>}
  </TeamSection>;
}
