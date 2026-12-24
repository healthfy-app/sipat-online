import type { EntryPage } from '@/api';
import { Stat } from '@/components/ui/page';
import { money } from '@/finance/format';
import { plural, whole } from '@/lib/format';
import { cn } from '@/lib/utils';

/** The four figures above the tabs: the four side by side, or two and two, never three and one left alone under them. */
export function EntrySummary({ numbers }: { numbers: EntryPage['numbers'] }) {
  return <section aria-label="Resumo das pendentes" className="@container"><div className="grid grid-cols-2 gap-3 @min-[46rem]:grid-cols-4 max-[480px]:*:px-4 max-[480px]:[&_strong]:text-xl">
    <Stat className="content-start" hint={numbers.unready > 0 ? `e mais ${whole(numbers.unready)} sem a senha criada` : numbers.ready > 0 ? 'com a senha já criada' : 'ninguém na fila'} label="Esperando você" value={whole(numbers.ready)} />
    <Stat className="content-start" hint={plural(numbers.due.count, 'empresa no prazo', 'empresas no prazo')} label="A receber" value={money(numbers.due.value)} />
    <Stat className={cn('content-start', numbers.late.count > 0 && '[&_strong]:text-destructive')} hint={plural(numbers.late.count, 'empresa fora do prazo', 'empresas fora do prazo')} label="Em atraso" value={money(numbers.late.value)} />
    <Stat className="content-start" hint="com a entrada liberada e pagas" label="Em dia" value={whole(numbers.settled)} />
  </div></section>;
}
