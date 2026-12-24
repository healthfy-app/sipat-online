import { planOptions } from '@/plans/planCatalog';
import type { CompanyPlan } from '@/api';
import { cn } from '@/lib/utils';
import { rowGrid } from './planRowGrid';

/** The plans and how many treinamentos each one offers. */
export default function PlanColumnHeads({ offered, total }: { offered: (target: CompanyPlan) => number; total: number }) {
  return (
    <>
      {/* the plans: column heads on a wide screen, a strip of counts on a phone */}
      <div className={cn('sticky top-0 z-10 grid grid-cols-4 gap-1.5 rounded-t-2xl border-b border-border bg-card/95 px-4 py-3 backdrop-blur md:gap-0', rowGrid)}>
        <span className="hidden text-xs font-bold tracking-wider text-muted-foreground uppercase md:block">Treinamento</span>
        {planOptions.map(option => {
          const Icon = option.icon;
          const count = offered(option.id);
          return <div className="flex flex-col items-center gap-1 text-center" key={option.id}>
            <span aria-hidden="true" className="grid size-8 place-items-center rounded-lg" style={{ backgroundColor: option.tint, color: option.ink }}><Icon className="size-4" /></span>
            <strong className="text-xs leading-none">{option.label}</strong>
            <span className={cn('text-[0.6875rem] leading-none tabular-nums', count === total ? 'text-muted-foreground' : 'font-semibold text-foreground')}>
              {count === total ? 'Todos' : `${count} de ${total}`}
            </span>
          </div>;
        })}
      </div>
    </>
  );
}
