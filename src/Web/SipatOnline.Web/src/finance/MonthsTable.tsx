import type { FinanceReport } from '@/api';
import { SortHead, useSort, sorted } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import { DrillText } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { cn } from '@/lib/utils';
import { monthKey, yearStep } from './drill/moneyGroups';
import { money, monthNames, type Scenario } from './format';
import { whole } from '@/lib/format';

const number = 'text-right tabular-nums';

type Column = 'month' | 'sales' | 'people' | 'received' | 'toReceive' | 'renewal' | 'sum';
/** The numbers of a month, or of the year, in the order of the table. */
type Row = Record<Exclude<Column, 'month'>, number>;

/** What the number of each column opens, and how it is written. */
const cells: { key: keyof Row; opens: Parameters<typeof yearStep>[0]; says: string; write: (value: number) => string }[] = [
  { key: 'sales', opens: 'vendas', says: 'Ver as vendas', write: whole },
  { key: 'people', opens: 'vendas', says: 'Ver as vendas', write: whole },
  { key: 'received', opens: 'recebido', says: 'Ver o que foi recebido', write: money },
  { key: 'toReceive', opens: 'a-receber', says: 'Ver o que falta receber', write: money },
  { key: 'renewal', opens: 'renovacoes', says: 'Ver as renovações', write: money },
  { key: 'sum', opens: 'tudo', says: 'Ver as vendas e as renovações', write: money },
];

/** The numbers of a line, each one opening what it adds up; a dash where there is none, so the months with money stand out. */
function Numbers({ row, month, onOpen }: { row: Row; month?: number; onOpen: (step: DrillStep) => void }) {
  return cells.map(({ key, opens, says, write }) => <TableCell className={cn(number, key === 'sum' && 'font-semibold')} key={key}>
    {row[key] > 0
      ? <DrillText className="text-foreground" onOpen={() => onOpen(yearStep(opens, month))} says={says}>{write(row[key])}</DrillText>
      : <span className="text-muted-foreground/60">—</span>}
  </TableCell>);
}

/** The year month by month, in numbers: what the chart draws, and the sales and people of each month. */
export function MonthsTable({ report, scenario, onOpen }: { report: FinanceReport; scenario: Scenario; onOpen: (step: DrillStep) => void }) {
  const { months, totals, year } = report;
  const thisMonth = report.today.slice(0, 7);
  const rowOf = ({ renewal, ...row }: Pick<(typeof months)[number], 'sales' | 'people' | 'received' | 'toReceive' | 'renewal'>): Row =>
    ({ ...row, renewal: renewal[scenario], sum: row.received + row.toReceive + renewal[scenario] });
  // it opens as the year goes; a title puts the months by its amount, the biggest first
  const sort = useSort<Column>('month', 'ascending', key => (key === 'month' ? 'ascending' : 'descending'));
  const shown = sorted(months.map(month => ({ month: month.month, ...rowOf(month) })), month => month[sort.key], sort.direction);
  // a month counts the people of each of its sales, and so does their sum; the top of the page counts each company once
  const allMonths = rowOf({ ...totals, people: months.reduce((sum, month) => sum + month.people, 0) });

  return <section aria-labelledby="finance-months" className="grid gap-3">
    <h2 className="m-0 text-base font-semibold" id="finance-months">Tabela mês a mês · {year}</h2>
    <Table>
      <TableHeader>
        <TableRow>
          <SortHead column="month" sort={sort}>Mês</SortHead>
          <SortHead className={number} column="sales" sort={sort}>Vendas</SortHead>
          <SortHead className={number} column="people" sort={sort}>Pessoas</SortHead>
          <SortHead className={number} column="received" sort={sort}>Recebido</SortHead>
          <SortHead className={number} column="toReceive" sort={sort}>A receber</SortHead>
          <SortHead className={number} column="renewal" sort={sort}>Renovação prevista</SortHead>
          <SortHead className={number} column="sum" sort={sort}>Soma do mês</SortHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {shown.map(month => {
          const current = thisMonth === monthKey(year, month.month);
          return <TableRow className={cn(current && 'bg-accent/50')} key={month.month}>
            <TableCell className="font-medium whitespace-nowrap first-letter:uppercase">
              {monthNames[month.month - 1]}{current && <span className="ml-2 text-xs font-normal text-muted-foreground">este mês</span>}
            </TableCell>
            <Numbers month={month.month} onOpen={onOpen} row={month} />
          </TableRow>;
        })}
      </TableBody>
      <tfoot>
        <TableRow className="border-t border-b-0 border-border bg-muted/50 font-semibold hover:bg-muted/50">
          <TableCell className="whitespace-nowrap">Total de {year}</TableCell>
          <Numbers onOpen={onOpen} row={allMonths} />
        </TableRow>
      </tfoot>
    </Table>
  </section>;
}
