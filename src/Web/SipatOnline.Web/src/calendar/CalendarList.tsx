import { useState, type CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { dayLabel, daysUntil } from '@/access/dates';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Badge } from '@/components/ui/badge';
import { EmptyState } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { SortHead, useSort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import { cn } from '@/lib/utils';
import type { Entry } from './calendarModel';
import { periodLabel } from './calendarWords';
import { CompanySwatch } from './DayTip';

type Column = 'company' | 'training' | 'first' | 'last' | 'days' | 'until';

const names = new Intl.Collator('pt-BR', { sensitivity: 'base', numeric: true });
const texts = (one: string, other: string) => (one === other ? 0 : one < other ? -1 : 1);

/** What each column is ordered by; a company with no last day goes after the ones that have it. */
const orders: Record<Column, (one: Entry, other: Entry) => number> = {
  company: (one, other) => names.compare(one.company.name, other.company.name),
  training: (one, other) => names.compare(one.training.title, other.training.title),
  first: (one, other) => texts(one.training.firstDay, other.training.firstDay),
  last: (one, other) => texts(one.training.lastDay, other.training.lastDay),
  days: (one, other) => one.training.days.length - other.training.days.length,
  until: (one, other) => texts(one.company.openUntil ?? '9999', other.company.openUntil ?? '9999'),
};

/** Where a training stands today, in the words of the lists. */
function Standing({ entry, today }: { entry: Entry; today: string }) {
  const { training } = entry;
  if (!training.isOut) return <Badge variant="outline">Rascunho</Badge>;
  if (today > training.lastDay) return <Badge variant="neutral">Encerrado</Badge>;
  if (today >= training.firstDay) return <Badge variant="success">Aberto</Badge>;
  const left = daysUntil(training.firstDay, new Date(`${today}T12:00:00-03:00`));
  return <Badge>{left === 1 ? 'Começa amanhã' : `Começa em ${left} dias`}</Badge>;
}

/** A date written under the title of a training, where the list has no room for its column. */
const under = 'text-xs tabular-nums text-muted-foreground';

/**
 * The calendar as a list: the same trainings of the same months, one per line, for who wants to read, order or copy them
 * and for who does not see the drawing.
 *
 * The columns follow the room the list has, not the window: beside the menu a wide window is a narrow list. The count of
 * days leaves first. In less room the dates go under the title of the training, so the list is read without moving it
 * sideways: first the two days of the training, and on a phone the day the company closes too.
 */
export function CalendarList({ entries, today, paints }: { entries: Entry[]; today: string; paints: ReadonlyMap<string, CSSProperties> }) {
  const order = useSort<Column>('first');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const sort = { ...order, by: (key: Column) => { order.by(key); setPage(0); } };

  if (entries.length === 0) return <EmptyState description="Mude os meses, ou mostre os rascunhos e as demonstrações." title="Nenhum treinamento nestes meses." />;

  const turn = order.direction === 'ascending' ? 1 : -1;
  const sorted = [...entries].sort((one, other) => turn * orders[order.key](one, other) || texts(one.training.firstDay, other.training.firstDay));
  const first = Math.min(page, Math.max(0, Math.ceil(sorted.length / size) - 1)) * size;
  return (
    <div className="@container grid min-w-0 gap-5">
      <Table aria-label="Treinamentos do calendário" panel>
        <TableHeader>
          <TableRow>
            <SortHead column="company" sort={sort}>Empresa</SortHead>
            <SortHead column="training" sort={sort}>Treinamento</SortHead>
            <SortHead className="@max-[48rem]:hidden" column="first" sort={sort}>Primeiro dia</SortHead>
            <SortHead className="@max-[48rem]:hidden" column="last" sort={sort}>Último dia</SortHead>
            <SortHead className="text-right @max-[72rem]:hidden" column="days" sort={sort}>Dias com data</SortHead>
            <SortHead className="@max-[30rem]:hidden" column="until" sort={sort}>Empresa aberta até</SortHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {sorted.slice(first, first + size).map(entry => (
            <TableRow key={entry.training.id}>
              <TableCell>
                <div className="flex min-w-0 items-center gap-3">
                  <CompanySwatch className="h-9 w-1.5 rounded-full" draft={!entry.training.isOut} paint={paints.get(entry.company.id)} />
                  <CompanyAvatar className="@max-[48rem]:hidden" logo={entry.company.logoReference} name={entry.company.name} />
                  <div className="grid min-w-28 gap-0.5 @min-[48rem]:min-w-52">
                    <Link aria-label={`Abrir empresa ${entry.company.name}`} className="leading-snug font-extrabold tracking-[-0.01em] text-foreground no-underline hover:underline" to={`/platform/companies/${entry.company.id}`}>
                      <span data-no-translate>{entry.company.name}</span>
                    </Link>
                    {entry.company.isDemo && <span className="text-xs text-muted-foreground">Demonstração</span>}
                  </div>
                </div>
              </TableCell>
              <TableCell>
                <div className="grid min-w-0 gap-1">
                  <div className="flex min-w-0 flex-wrap items-center gap-x-2.5 gap-y-1">
                    <Link className="min-w-0 font-semibold leading-snug text-foreground no-underline hover:underline" to={`/platform/companies/${entry.company.id}/treinamentos/${entry.training.id}`}>
                      <span data-no-translate>{entry.training.title}</span>
                    </Link>
                    <Standing entry={entry} today={today} />
                  </div>
                  <span className={cn(under, '@min-[48rem]:hidden')}>{periodLabel(entry.training.firstDay, entry.training.lastDay)}</span>
                  {entry.company.openUntil && <span className={cn(under, '@min-[30rem]:hidden')}>{`Aberta até ${dayLabel(entry.company.openUntil)}`}</span>}
                </div>
              </TableCell>
              <TableCell className="whitespace-nowrap tabular-nums @max-[48rem]:hidden">{dayLabel(entry.training.firstDay)}</TableCell>
              <TableCell className="whitespace-nowrap tabular-nums @max-[48rem]:hidden">{dayLabel(entry.training.lastDay)}</TableCell>
              <TableCell className="text-right tabular-nums @max-[72rem]:hidden">{entry.training.days.length}</TableCell>
              <TableCell className="whitespace-nowrap tabular-nums @max-[30rem]:hidden">
                {entry.company.openUntil ? dayLabel(entry.company.openUntil) : <span className="text-muted-foreground">Sem prazo</span>}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      <Pagination label="Paginação dos treinamentos" onPage={setPage} onSize={setSize} page={first / size} size={size} total={sorted.length} />
    </div>
  );
}
