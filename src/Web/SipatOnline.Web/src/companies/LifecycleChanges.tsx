import { History } from 'lucide-react';
import type { CompanyRenewals } from '@/api';
import { dayLabel } from '@/access/dates';
import { cn } from '@/lib/utils';
import LifecycleCard from './LifecycleCard';
import { dayOf } from './termFigure';

/** A day of the record ("2027-01-15") as the operator reads it; other words ("sem prazo") as they are. */
const dayText = (text: string) => text.replace(/(\d{4})-(\d{2})-(\d{2})/g, '$3/$2/$1');

/** "2027-01-15→2027-02-14 · motivo" split into the change ("15/01/2027 → 14/02/2027") and where it came from ("motivo"). */
function changeOf(detail: string): { change: string; origin: string } {
  const [days, ...rest] = detail.split(' · ');
  return { change: dayText(days).replace('→', ' → '), origin: rest.join(' · ') };
}

/** The latest changes of the company's last day, newest first, as a small timeline: the day, before → after, and the origin. */
export default function LifecycleChanges({ history, failed }: { history: CompanyRenewals | null; failed: boolean }) {
  const quiet = !history ? (failed ? 'Não foi possível ler agora.' : 'Carregando...') : history.changes.length === 0 ? 'Nenhuma mudança de prazo registrada.' : null;
  const changes = history?.changes ?? [];
  return <LifecycleCard icon={History} label="Histórico do prazo" quiet={quiet} title="Histórico do prazo">
    <ol className="m-0 grid list-none p-0">
      {changes.map((record, index) => {
        const { change, origin } = changeOf(record.detail);
        const last = index === changes.length - 1;
        return <li className={cn('relative grid gap-0.5 pl-6', !last && 'pb-4')} key={`${record.at}-${record.detail}`}>
          {!last && <span aria-hidden="true" className="absolute top-3 bottom-0 left-[4.5px] w-px bg-border" />}
          <span aria-hidden="true" className={cn('absolute top-1 left-0 size-2.5 rounded-full ring-4 ring-card', index === 0 ? 'bg-primary' : 'bg-zinc-300')} />
          <span className="text-xs text-muted-foreground tabular-nums">{dayLabel(dayOf(record.at))}</span>
          <span className="text-sm font-medium tabular-nums [overflow-wrap:anywhere]">{change}</span>
          {origin && <span className="text-[0.8125rem] text-muted-foreground [overflow-wrap:anywhere]">{origin}</span>}
        </li>;
      })}
    </ol>
  </LifecycleCard>;
}
