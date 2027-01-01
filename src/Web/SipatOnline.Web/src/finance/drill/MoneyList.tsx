import { RefreshCw } from 'lucide-react';
import { Fragment, useMemo } from 'react';
import { dayLabel } from '@/access/dates';
import { Badge } from '@/components/ui/badge';
import { RecordList } from '@/drill/RecordList';
import { countColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { plural } from '@/lib/format';
import { money, originNames } from '../format';
import { StatusBadge } from '../SaleLines';
import type { MoneyGroup } from './moneyGroups';
import type { MoneyLine } from './moneyLines';

type Column = 'company' | 'day' | 'people' | 'origin' | 'status' | 'value';
const words = (line: MoneyLine) => [line.company];
const standings: MoneyLine['status'][] = ['late', 'due', 'received', 'renewal'];

function Standing({ line: { status } }: { line: MoneyLine }) {
  return status === 'renewal' ? <Badge variant="neutral"><RefreshCw aria-hidden="true" />Renovação prevista</Badge> : <StatusBadge status={status} />;
}

/** `many`: the lines do not all stand the same, so each one says how it does; under the company, where the page is narrow. */
const columnsOf = (many: boolean, soonest?: boolean): RecordColumn<MoneyLine, Column>[] => [
  {
    key: 'company', label: 'Empresa', by: line => line.company, show: line => <span className="grid justify-items-start gap-0.5">
      <strong className="font-medium wrap-anywhere" data-no-translate>{line.company}</strong>{many && <span className="sm:hidden"><Standing line={line} /></span>}
    </span>,
  },
  { key: 'day', label: 'Data', by: line => line.day, show: line => dayLabel(line.day), first: soonest ? 'ascending' : 'descending', className: 'whitespace-nowrap tabular-nums' },
  { ...countColumn<MoneyLine, Column>('people', 'Pessoas', line => line.people), className: 'text-right tabular-nums max-sm:hidden' },
  { key: 'origin', label: 'Origem', by: line => line.origin && originNames[line.origin], className: 'whitespace-nowrap max-sm:hidden' },
  ...(many ? [{ key: 'status', label: 'Situação', by: line => standings.indexOf(line.status), show: line => <Standing line={line} />, className: 'max-sm:hidden' } satisfies RecordColumn<MoneyLine, Column>] : []),
  { key: 'value', label: 'Valor', by: line => line.value, show: line => money(line.value), first: 'descending', className: 'whitespace-nowrap text-right font-medium tabular-nums' },
];

/** What the list adds up to, so that the number is seen again beside it. */
export function AboutMoney({ group: { period, note, lines } }: { group: MoneyGroup }) {
  const renewals = lines.filter(line => line.status === 'renewal').length;
  const sales = lines.length - renewals;
  const said = [
    period, sales > 0 && plural(sales, 'venda', 'vendas'), renewals > 0 && plural(renewals, 'renovação', 'renovações'),
    money(lines.reduce((sum, line) => sum + line.value, 0)), note,
  ].filter(Boolean);
  return said.map((text, index) => <Fragment key={index}>{index > 0 && ' · '}<span>{text}</span></Fragment>);
}

/** The sales and the renewals behind a number of money; each one opens its company, with all of its sales. */
export function MoneyList({ group: { title, lines, soonest }, onOpen }: { group: MoneyGroup; onOpen: (company: string) => void }) {
  const many = new Set(lines.map(line => line.status)).size > 1;
  const columns = useMemo(() => columnsOf(many, soonest), [many, soonest]);
  return <RecordList columns={columns} empty="Nenhuma venda aqui." find="Buscar empresa" label={title} onOpen={line => onOpen(line.of)} rows={lines} start="day" words={words} />;
}
