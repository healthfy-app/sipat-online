import { Lock } from 'lucide-react';
import { dayAndMonth } from '@/trainings/dayOpening';
import { percentOf } from './dashboardText';
import { statusColors } from './statusColors';
import type { DayStanding } from './whereAreThey';

export default function DayPresence({ days }: { days: readonly DayStanding[] }) {
  return (
    <div className="grid gap-3">
      <ul aria-label="Presença em cada dia" className="m-0 grid list-none gap-3 p-0">
        {days.map(day => (
          <li className="grid gap-1.5" key={day.key}>
            <span className="flex flex-wrap items-baseline justify-between gap-x-3 text-sm">
              <span className="min-w-0 break-words">
                <span className="font-semibold" data-no-translate="name">{day.name}</span>
                {day.title && <span className="text-muted-foreground" data-no-translate>{` · ${day.title}`}</span>}
              </span>
              {day.closed
                ? <span className="inline-flex items-center gap-1 text-xs text-muted-foreground"><Lock aria-hidden="true" className="size-3" />{`Abre em ${dayAndMonth(day.opensOn!)}`}</span>
                : <span className="text-xs tabular-nums text-muted-foreground">{`${day.done.toLocaleString('pt-BR')} de ${day.people.toLocaleString('pt-BR')} · ${percentOf(day.done, day.people)}%`}</span>}
            </span>
            <span aria-hidden="true" className="flex h-2 gap-0.5 overflow-hidden rounded-full bg-muted">
              {!day.closed && day.done > 0 && <span className="h-full rounded-full" style={{ width: `${(day.done / day.people) * 100}%`, backgroundColor: statusColors.completed }} />}
              {!day.closed && day.started > 0 && <span className="h-full rounded-full" style={{ width: `${(day.started / day.people) * 100}%`, backgroundColor: statusColors['in-progress'] }} />}
            </span>
          </li>
        ))}
      </ul>
      <p className="m-0 flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
        <span className="inline-flex items-center gap-1.5"><span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors.completed }} />Concluíram o dia</span>
        <span className="inline-flex items-center gap-1.5"><span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors['in-progress'] }} />Começaram</span>
      </p>
    </div>
  );
}
