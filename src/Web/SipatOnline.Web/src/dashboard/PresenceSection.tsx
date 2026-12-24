import { cn } from '@/lib/utils';
import DashboardPanel from './DashboardPanel';
import { pluralize } from './dashboardText';
import DayPresence from './DayPresence';
import PeopleSplit from './PeopleSplit';
import type { Standing } from './whereAreThey';

/** How the people are and who was present in each day. */
export default function PresenceSection({ standing, people, selected, onSelect }: {
  standing: Standing; people: number; selected: string | null; onSelect: (key: string) => void;
}) {
  return (
    <section aria-label="Situação das pessoas e presença por dia" className={cn('grid gap-4', standing.phase !== 'before' && 'lg:grid-cols-2')}>
      {standing.phase !== 'before' && <DashboardPanel count={pluralize(people, 'pessoa', 'pessoas')} id="people-split-title" title="Como estão as pessoas">
        <PeopleSplit onSelect={onSelect} selected={selected} standing={standing} />
      </DashboardPanel>}
      <DashboardPanel count={pluralize(standing.days.length, 'dia', 'dias')} id="day-presence-title" title="Presença por dia">
        <DayPresence days={standing.days} />
      </DashboardPanel>
    </section>
  );
}
