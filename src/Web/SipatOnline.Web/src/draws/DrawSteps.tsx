import { Check } from 'lucide-react';
import { cn } from '@/lib/utils';

/**
 * Where one is in the steps of a draw: each step with its number (a tick once done) and its name, joined by a line that
 * takes the company's colour as one goes on. A step is a button: touching it goes there, when the ones before allow it.
 */
export default function DrawSteps({ labels, current, onGo }: { labels: string[]; current: number; onGo: (step: number) => void }) {
  return <ol aria-label="Passos do sorteio" className="m-0 flex list-none items-center gap-2 p-0">
    {labels.map((label, index) => {
      const done = index < current;
      const here = index === current;
      return <li className={cn('flex min-w-0 items-center gap-2', index > 0 && 'flex-1')} key={label}>
        {index > 0 && <span aria-hidden="true" className={cn('h-0.5 min-w-3 flex-1 rounded-full transition-colors duration-300', done || here ? 'bg-primary' : 'bg-border')} />}
        <button aria-current={here ? 'step' : undefined} onClick={() => onGo(index)} type="button"
          className="group m-0 inline-flex min-h-9 min-w-0 cursor-pointer items-center gap-2 rounded-full border-0 bg-transparent p-0 pr-1 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring">
          <span className={cn('grid size-7 shrink-0 place-items-center rounded-full text-xs font-bold tabular-nums transition-[background-color,color,box-shadow] duration-300',
            here ? 'bg-primary text-primary-foreground shadow-[0_0_0_4px_color-mix(in_oklab,var(--color-primary)_16%,transparent)]'
              : done ? 'bg-accent text-accent-foreground group-hover:bg-primary group-hover:text-primary-foreground' : 'bg-muted text-muted-foreground')}>
            {done ? <Check aria-hidden="true" className="size-3.5" strokeWidth={3} /> : index + 1}
          </span>
          <span className={cn('truncate text-sm font-semibold transition-colors duration-300', here ? 'text-foreground' : 'text-muted-foreground max-[560px]:sr-only')}>{label}</span>
        </button>
      </li>;
    })}
  </ol>;
}
