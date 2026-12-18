import { Building2, Globe, RefreshCw } from 'lucide-react';
import type { CompanyRenewals } from '@/api';
import { dayLabel } from '@/access/dates';
import { cn } from '@/lib/utils';
import LifecycleCard from './LifecycleCard';
import { dayOf } from './termFigure';

/**
 * How many times the company was opened again, large, and each time as a row: the day, by the site or by the operation,
 * and until when. The purchase that opened the company is not a renewal.
 */
export default function LifecycleRenewals({ renewals, history, failed }: { renewals: number; history: CompanyRenewals | null; failed: boolean }) {
  const quiet = !history ? (failed ? 'Não foi possível ler agora.' : 'Carregando...') : history.renewals.length === 0 ? 'Ainda não renovou.' : null;
  return <LifecycleCard figure={<>
    <strong className="text-[1.75rem] leading-tight font-semibold tracking-tight tabular-nums">{renewals}</strong>
    <span className="text-xs text-muted-foreground">A compra que abriu a empresa não conta.</span>
  </>} icon={RefreshCw} label={`Renovações: ${renewals}`} quiet={quiet} title="Renovações">
    <ul className="m-0 grid list-none p-0">
      {history?.renewals.map((renewal, index) => {
        const Origin = renewal.origin === 'site' ? Globe : Building2;
        return <li className={cn('flex flex-wrap items-center gap-x-3 gap-y-1 py-2.5 text-sm', index > 0 && 'border-t border-border')} key={`${renewal.at}-${renewal.origin}`}>
          <span className="w-24 font-medium tabular-nums">{dayLabel(dayOf(renewal.at))}</span>
          <span className="inline-flex items-center gap-1.5 text-muted-foreground"><Origin aria-hidden="true" className="size-3.5" />{renewal.origin === 'site' ? 'pelo site' : 'pela operação'}</span>
          {renewal.until && <span className="ml-auto font-medium tabular-nums">até {dayLabel(renewal.until)}</span>}
        </li>;
      })}
    </ul>
  </LifecycleCard>;
}
