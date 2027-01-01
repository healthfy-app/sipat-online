import type { EntryPage } from '@/api';
import { Stat } from '@/components/ui/page';
import { money } from '@/finance/format';
import { plural, whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import { alone, type Alone, type Tab } from './entryGroups';

/**
 * The four figures above the tabs: the four side by side, or two and two, never three and one left alone under them. Each
 * one lists, right below, the companies it counts; pressed again, the list goes back to all the pending ones.
 */
export function EntrySummary({ numbers, tab, only, onShow }: {
  numbers: EntryPage['numbers']; tab: Tab; only: Alone | null; onShow: (tab: Tab, only?: Alone | null) => void;
}) {
  const part = (which: Alone, count: number) => ({
    label: alone[which].title, pressed: only === which, onClick: count > 0 ? () => onShow('pendentes', only === which ? null : which) : undefined,
  });
  const settled = tab === 'em-dia';
  return <section aria-label="Resumo das pendentes" className="@container"><div className="grid grid-cols-2 gap-3 @min-[46rem]:grid-cols-4 max-[480px]:*:px-4 max-[480px]:[&_strong]:text-xl">
    <Stat {...part('esperando', numbers.ready)} className="content-start" hint={numbers.unready > 0 ? `e mais ${whole(numbers.unready)} sem a senha criada` : numbers.ready > 0 ? 'com a senha já criada' : 'ninguém na fila'} value={whole(numbers.ready)} />
    <Stat {...part('a-receber', numbers.due.count)} className="content-start" hint={plural(numbers.due.count, 'empresa no prazo', 'empresas no prazo')} value={money(numbers.due.value)} />
    <Stat {...part('em-atraso', numbers.late.count)} className={cn('content-start', numbers.late.count > 0 && '[&_strong]:text-destructive')} hint={plural(numbers.late.count, 'empresa fora do prazo', 'empresas fora do prazo')} value={money(numbers.late.value)} />
    <Stat className="content-start" hint="com a entrada liberada e pagas" label="Em dia" onClick={numbers.settled > 0 ? () => onShow(settled ? 'pendentes' : 'em-dia') : undefined} pressed={settled} value={whole(numbers.settled)} />
  </div></section>;
}
