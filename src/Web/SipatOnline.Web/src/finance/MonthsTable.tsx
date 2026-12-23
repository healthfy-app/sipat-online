import type { FinanceReport } from '@/api';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { cn } from '@/lib/utils';
import { money, monthNames, type Scenario } from './format';
import { whole } from '@/lib/format';

const number = 'text-right tabular-nums';

/** An amount in a cell; a dash where there is none, so the months with money stand out. */
const amount = (value: number) => (value > 0 ? money(value) : <span className="text-muted-foreground/60">—</span>);

/** The year month by month, in numbers: what the chart draws, and the sales and people of each month. */
export function MonthsTable({ report, scenario }: { report: FinanceReport; scenario: Scenario }) {
  const { months, totals, year } = report;
  const thisMonth = report.today.slice(0, 7);
  const people = months.reduce((sum, month) => sum + month.people, 0);
  const renewals = totals.renewal[scenario];

  return <section aria-labelledby="finance-months" className="grid gap-3">
    <h2 className="m-0 text-base font-semibold" id="finance-months">Tabela mês a mês · {year}</h2>
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Mês</TableHead>
          <TableHead className={number}>Vendas</TableHead>
          <TableHead className={number}>Pessoas</TableHead>
          <TableHead className={number}>Recebido</TableHead>
          <TableHead className={number}>A receber</TableHead>
          <TableHead className={number}>Renovação prevista</TableHead>
          <TableHead className={number}>Soma do mês</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {months.map(month => {
          const current = thisMonth === `${year}-${String(month.month).padStart(2, '0')}`;
          const sum = month.received + month.toReceive + month.renewal[scenario];
          return <TableRow className={cn(current && 'bg-accent/50')} key={month.month}>
            <TableCell className="font-medium whitespace-nowrap first-letter:uppercase">
              {monthNames[month.month - 1]}{current && <span className="ml-2 text-xs font-normal text-muted-foreground">este mês</span>}
            </TableCell>
            <TableCell className={number}>{month.sales > 0 ? whole(month.sales) : amount(0)}</TableCell>
            <TableCell className={number}>{month.people > 0 ? whole(month.people) : amount(0)}</TableCell>
            <TableCell className={number}>{amount(month.received)}</TableCell>
            <TableCell className={number}>{amount(month.toReceive)}</TableCell>
            <TableCell className={number}>{amount(month.renewal[scenario])}</TableCell>
            <TableCell className={cn(number, 'font-semibold')}>{amount(sum)}</TableCell>
          </TableRow>;
        })}
      </TableBody>
      <tfoot>
        <TableRow className="border-t border-b-0 border-border bg-muted/50 font-semibold hover:bg-muted/50">
          <TableCell className="whitespace-nowrap">Total de {year}</TableCell>
          <TableCell className={number}>{whole(totals.sales)}</TableCell>
          <TableCell className={number}>{whole(people)}</TableCell>
          <TableCell className={number}>{money(totals.received)}</TableCell>
          <TableCell className={number}>{money(totals.toReceive)}</TableCell>
          <TableCell className={number}>{money(renewals)}</TableCell>
          <TableCell className={number}>{money(totals.received + totals.toReceive + renewals)}</TableCell>
        </TableRow>
      </tfoot>
    </Table>
  </section>;
}
