import type { FinanceCompanyRow } from '@/api';
import { whole } from '@/lib/format';
import { money, type sitePriceOf } from './format';

/** What the sale comes to per person, and how it compares with the price table of the site. */
export function SaleValueNote({ each, value, company, table, beyond }: {
  each: number; value: number | null; company: FinanceCompanyRow | null; table: ReturnType<typeof sitePriceOf>; beyond: boolean;
}) {
  return <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm" role="status">
    <strong className="font-semibold">{money(each)} por pessoa.</strong>
    {table && value !== null && company?.plan && <>
      {' '}Pela tabela do site, o {company.plan} para até {whole(table.top)} pessoas custa {money(table.value)}.
      {value === table.value ? ' É o mesmo valor desta venda.' : ` Esta venda está ${money(Math.abs(value - table.value))} ${value > table.value ? 'acima' : 'abaixo'} da tabela.`}
    </>}
    {beyond && ' Para tantas pessoas o site não tem preço: é sob consulta.'}
  </p>;
}
