import { Lock } from 'lucide-react';
import { DrillNumber } from '@/drill/DrillNumber';
import { whole } from '@/lib/format';
import { dayAndMonth } from '@/trainings/dayOpening';
import { percentOf } from './dashboardText';
import { dayKey } from './drill/peopleGroups';
import { statusColors } from './statusColors';
import type { DayStanding } from './whereAreThey';

const parts = [
  { how: 'concluiram', label: 'Concluíram', color: statusColors.completed, of: (day: DayStanding) => day.done },
  { how: 'comecaram', label: 'Começaram', color: statusColors['in-progress'], of: (day: DayStanding) => day.started },
  { how: 'nao-comecaram', label: 'Não começaram', color: statusColors['not-started'], of: (day: DayStanding) => day.notStarted },
] as const;

/** What became of each day: how many finished it, are in it and have not begun it. Each number opens who they are. */
export default function DayPresence({ days, onOpen }: { days: readonly DayStanding[]; onOpen: (key: string) => void }) {
  return (
    <div className="grid gap-3">
      <ul aria-label="Presença em cada dia" className="m-0 grid list-none gap-4 p-0">
        {days.map((day, index) => (
          <li className="grid gap-1.5" key={day.key}>
            <span className="flex flex-wrap items-baseline justify-between gap-x-3 text-sm">
              <span className="min-w-0 break-words">
                <span className="font-semibold" data-no-translate="name">{day.name}</span>
                {day.title && <span className="text-muted-foreground" data-no-translate>{` · ${day.title}`}</span>}
              </span>
              {day.closed
                ? <span className="inline-flex items-center gap-1 text-xs text-muted-foreground"><Lock aria-hidden="true" className="size-3" />{`Abre em ${dayAndMonth(day.opensOn!)}`}</span>
                : <span className="text-xs tabular-nums text-muted-foreground">{`${whole(day.done.size)} de ${whole(day.people)} · ${percentOf(day.done.size, day.people)}%`}</span>}
            </span>
            {!day.closed && <>
              <span aria-hidden="true" className="flex h-2 gap-0.5 overflow-hidden rounded-full bg-muted">
                {parts.filter(({ how, of }) => how !== 'nao-comecaram' && of(day).size > 0)
                  .map(({ how, color, of }) => <span className="h-full rounded-full" key={how} style={{ width: `${(of(day).size / day.people) * 100}%`, backgroundColor: color }} />)}
              </span>
              <span className="flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
                {parts.map(({ how, label, color, of }) => <span className="inline-flex items-center gap-1.5" key={how}>
                  <span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: color }} />{label}
                  <DrillNumber className="font-semibold" onOpen={() => onOpen(dayKey(index, how))} value={of(day).size} />
                </span>)}
              </span>
            </>}
          </li>
        ))}
      </ul>
    </div>
  );
}
