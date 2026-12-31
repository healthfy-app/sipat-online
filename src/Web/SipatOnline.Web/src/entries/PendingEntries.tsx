import type { ReactNode } from 'react';
import type { EntryPage, EntryRow } from '@/api';
import { Button } from '@/components/ui/button';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import { alone, type Alone } from './entryGroups';
import { byPlace } from './entryStatus';

type Props = {
  page: EntryPage;
  /** The number of the top whose companies are the only ones listed. */
  only: Alone | null;
  onAll: () => void;
  cards: (label: string, rows: EntryRow[]) => ReactNode;
  nothing: (title: string, description: string) => ReactNode;
};

/** The pending ones: to decide about and owing, or only the ones a number of the top counts. */
export function PendingEntries({ page, only, onAll, cards, nothing }: Props) {
  if (only) {
    const { title } = alone[only];
    return <Group action={<Button onClick={onAll} size="sm" variant="ghost">Ver todas as pendentes</Button>} count={page.totalCount} title={title}>
      {page.items.length > 0 ? cards(title, page.items) : nothing('Nenhuma empresa aqui agora', 'As que estavam neste número já mudaram de lugar.')}
    </Group>;
  }
  const { deciding, owing } = byPlace(page.items);
  return <>
    {page.counts.deciding + page.counts.owing === 0 && nothing('Nada pendente', 'Ninguém espera a sua liberação, e quem já entrou pagou.')}
    {deciding.length > 0 && <Group count={page.counts.deciding} title="Esperando a sua decisão" urgent>{cards('Esperando a sua decisão', deciding)}</Group>}
    {owing.length > 0 && <Group count={page.counts.owing} title="Já liberadas, falta o pagamento">{cards('Já liberadas, falta o pagamento', owing)}</Group>}
  </>;
}

/** Companies under what they have in common, with how many they are. */
function Group({ title, count, urgent = false, action, children }: { title: string; count: number; urgent?: boolean; action?: ReactNode; children: ReactNode }) {
  return <section aria-label={title} className="grid min-w-0 gap-4">
    <div className="flex flex-wrap items-center justify-between gap-2">
      <h2 className="m-0 flex items-center gap-2 text-[0.9375rem] leading-snug font-semibold">
        {title} <span className={cn('min-w-6 rounded-full px-1.5 py-px text-center text-xs tabular-nums', urgent ? 'bg-signal font-bold text-on-signal' : 'bg-muted font-medium text-muted-foreground')}>{whole(count)}</span>
      </h2>
      {action}
    </div>
    {children}
  </section>;
}
