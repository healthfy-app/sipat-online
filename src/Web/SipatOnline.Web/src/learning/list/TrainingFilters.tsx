import { cn } from '@/lib/utils';
import type { TrainingState } from '@/learning/trainings';

/** The filter of the boxes, by where the person is in each, with the color it has on them. */
export const filters: { state: TrainingState; dot: string; text: string }[] = [
  { state: 'progress', dot: 'bg-signal', text: 'Em andamento' },
  { state: 'todo', dot: 'bg-white', text: 'Para fazer' },
  { state: 'soon', dot: 'bg-white/45', text: 'Em breve' },
  { state: 'done', dot: 'bg-mint', text: 'Concluídos' },
  { state: 'ended', dot: 'bg-white/45', text: 'Encerrados' },
];

/** Only the states the person has, each with how many; on a phone they slide. */
export function TrainingFilters({ offered, total, filter, onChoose }: {
  offered: ((typeof filters)[number] & { count: number })[];
  total: number;
  filter: TrainingState | null;
  onChoose: (state: TrainingState | null) => void;
}) {
  return <div aria-label="Filtrar os treinamentos" className="-mx-1 flex gap-2 overflow-x-auto p-1 [scrollbar-width:none] max-[640px]:col-span-full max-[640px]:mt-1" role="group">
    {[{ state: null, dot: null, text: 'Todos', count: total }, ...offered].map(({ state, dot, text, count }) => <button aria-pressed={filter === state}
      className={cn('inline-flex min-h-10! shrink-0 cursor-pointer items-center gap-2 rounded-full border-0 px-3.5 text-[0.875rem]! leading-none! font-bold! whitespace-nowrap tabular-nums',
        'transition-[background-color,scale] duration-200 ease-out active:scale-[0.97] focus-visible:outline-3! focus-visible:outline-offset-1! focus-visible:outline-signal!',
        filter === state ? 'bg-white text-(--rank-ink,var(--color-forest-deep))' : 'bg-white/10 text-white hover:bg-white/18')}
      key={text} onClick={() => onChoose(state)} type="button">
      {dot && <span aria-hidden="true" className={cn('size-2 rounded-full', filter === state && state !== 'progress' ? 'bg-action' : dot)} />}
      {text} <span className={filter === state ? 'text-ink-soft' : 'text-white/70'}>{count}</span>
    </button>)}
  </div>;
}
