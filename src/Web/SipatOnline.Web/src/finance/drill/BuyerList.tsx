import type { FinanceReport } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import type { DrillStep } from '@/drill/drillSteps';
import { RecordList } from '@/drill/RecordList';
import { countColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { companyKey } from '../companyKey';
import { money, perPerson } from '../format';

interface Buyer { id: string; name: string; sales: number; people: number; sold: number; each: number | null }
type Column = 'name' | 'sales' | 'people' | 'sold' | 'each';

/** The numbers that are of the companies that bought, by their word in the address: the title of the list and the column that says the number. */
export const buyerNumbers = {
  '': { title: 'Empresas que compraram', by: 'sold' },
  pessoas: { title: 'Pessoas nas vendas', by: 'people' },
  'por-pessoa': { title: 'Valor por pessoa', by: 'each' },
} as const satisfies Record<string, { title: string; by: Column }>;
export type BuyerNumber = keyof typeof buyerNumbers;
export const buyersKind = 'empresas';
export const buyersStep = (number: BuyerNumber): DrillStep => ({ kind: buyersKind, about: number || undefined });

const amount = 'whitespace-nowrap text-right tabular-nums';
const words = (buyer: Buyer) => [buyer.name];
const all: RecordColumn<Buyer, Column>[] = [
  {
    key: 'name', label: 'Empresa', by: buyer => buyer.name, show: buyer => <span className="flex min-w-0 items-center gap-2.5">
      <CompanyAvatar className="size-7 text-xs" name={buyer.name} /><strong className="font-medium wrap-anywhere" data-no-translate>{buyer.name}</strong>
    </span>,
  },
  countColumn('sales', 'Vendas', buyer => buyer.sales),
  countColumn('people', 'Pessoas', buyer => buyer.people),
  { key: 'each', label: 'Por pessoa', by: buyer => buyer.each, show: buyer => money(buyer.each ?? 0), first: 'descending', className: amount },
  { key: 'sold', label: 'Valor', by: buyer => buyer.sold, show: buyer => money(buyer.sold), first: 'descending', className: amount },
];
/** On a narrow page, the company, its value and the column that says the number. */
const columnsBy = (by: Column) => all.map(column => (['name', 'sold', by].includes(column.key) ? column : { ...column, className: `${column.className} max-sm:hidden` }));
const columns = { sold: columnsBy('sold'), people: columnsBy('people'), each: columnsBy('each') };

/** The companies that bought in the year, by the number that was clicked: each one with its sales, its people and what it is worth. */
export function BuyerList({ report, number, onOpen }: { report: FinanceReport; number: BuyerNumber; onOpen: (company: string) => void }) {
  const { title, by } = buyerNumbers[number];
  const buyers = report.companies.filter(company => company.sales.length > 0).map((company): Buyer => {
    const sold = company.received + company.toReceive;
    return { id: companyKey(company), name: company.name, sales: company.sales.length, people: company.people, sold, each: perPerson(sold, company.people) };
  });
  return <RecordList columns={columns[by]} empty="Nenhuma empresa comprou neste ano." find="Buscar empresa" label={title} onOpen={buyer => onOpen(buyer.id)} rows={buyers} start={by} words={words} />;
}
