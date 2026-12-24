import { Check } from 'lucide-react';
import { cn } from '../lib/cn';

const stepNames = ['Empresa', 'Administrador', 'Pagamento'];

/** Where the purchase is: the steps done, the one on screen and those to come. */
export function StepList({ step }: { step: number }) {
  return (
    <ol aria-label="Etapas da compra" className="flex flex-wrap gap-2 sm:gap-2.5">
      {stepNames.map((label, index) => {
        const number = index + 1;
        const now = number === step;
        const done = number < step;
        return (
          <li key={label} aria-current={now ? 'step' : undefined}
            className={cn('flex items-center gap-2.5 rounded-full py-2 pr-3.5 pl-2 text-sm font-bold transition-colors duration-300', now ? 'bg-forest-900 text-white dark:bg-mint-300 dark:text-forest-950' : done ? 'bg-mint-50 text-leaf' : 'bg-canvas text-muted')}>
            <span className={cn('grid size-7 place-items-center rounded-full text-[13px] font-extrabold transition-colors duration-300', now ? 'bg-signal text-forest-900' : done ? 'bg-brand text-white dark:text-forest-950' : 'bg-surface text-muted')}>
              {done ? <Check aria-hidden="true" className="size-4" /> : number}
            </span>
            {label}{done && <span className="sr-only"> (feita)</span>}
          </li>
        );
      })}
    </ol>
  );
}
