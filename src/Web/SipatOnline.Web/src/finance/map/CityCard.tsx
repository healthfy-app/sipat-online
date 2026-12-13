import type { FinanceReport } from '@/api';
import { money, plural, whole } from '../format';
import { marketSizes, type PlacedMarketCompany } from './marketNumbers';
import type { ClientPlace } from './places';

const heading = 'm-0 text-xs font-semibold';
const shown = 3;
const More = ({ count }: { count: number }) => (count > shown ? <li className="text-xs text-muted-foreground">e mais {count - shown}</li> : null);

/** A client in the box: the whole company, whatever unit is here, with what Gestor financeiro has of it in the year. */
function Client({ places, finance }: { places: ClientPlace[]; finance: FinanceReport | null }) {
  const { company, city } = places[0];
  const units = places.flatMap(item => (item.unit && item.unit.name !== city.name ? [item.unit.name] : []));
  const sold = finance?.companies.find(row => row.id === company.id);
  return <li className="grid gap-1">
    <span className="grid">
      <span className="text-sm font-medium">{company.name}</span>
      {units.length > 0 && <span className="text-xs text-muted-foreground">{units.length === 1 ? 'Unidade' : 'Unidades'} {units.join(', ')}</span>}
      <span className="text-xs text-muted-foreground">{company.plan ? `Plano ${company.plan} · ` : ''}{plural(company.employeeCount, 'pessoa', 'pessoas')} na empresa</span>
    </span>
    {finance && (sold && sold.sales.length > 0
      ? <dl className="m-0 grid grid-cols-[auto_auto] justify-between gap-x-6 gap-y-0.5 text-xs">
        <dt className="text-muted-foreground">Recebido em {finance.year}</dt><dd className="m-0 text-right font-semibold tabular-nums">{money(sold.received)}</dd>
        <dt className="text-muted-foreground">A receber</dt><dd className="m-0 text-right font-semibold tabular-nums">{money(sold.toReceive)}</dd>
      </dl>
      : <span className="text-xs text-muted-foreground">Sem venda registrada em {finance.year}</span>)}
  </li>;
}

/** What opens over a city when the mouse is on its circle: its clients with their finance, the companies to go after and its market. */
export function CityCard({ name, uf, clients, finance, prospects, market }: {
  name: string; uf: string; clients: ClientPlace[]; finance: FinanceReport | null; prospects: PlacedMarketCompany[]; market: { small: number; medium: number } | null;
}) {
  const byCompany = [...new Set(clients.map(item => item.company.id))].map(id => clients.filter(item => item.company.id === id));
  return <div className="grid gap-3 p-3 text-left">
    <p className="m-0 text-sm font-semibold">{name}, {uf}</p>
    {byCompany.length > 0 && <div className="grid gap-1">
      <p className={`${heading} text-primary`}>{byCompany.length === 1 ? 'Cliente' : 'Clientes'}</p>
      <ul className="m-0 grid list-none gap-2.5 p-0">
        {byCompany.slice(0, shown).map(places => <Client finance={finance} key={places[0].company.id} places={places} />)}
        <More count={byCompany.length} />
      </ul>
    </div>}
    {prospects.length > 0 && <div className="grid gap-1">
      <p className={`${heading} text-warning`}>Para prospectar</p>
      <ul className="m-0 grid list-none gap-1.5 p-0">
        {prospects.slice(0, shown).map(({ company }) => <li className="grid" key={company.id}>
          <span className="text-sm font-medium">{company.name}</span>
          <span className="text-xs text-muted-foreground">{marketSizes[company.size]}</span>
        </li>)}
        <More count={prospects.length} />
      </ul>
    </div>}
    {market && <p className="m-0 text-xs leading-relaxed">
      <strong className="font-semibold">{whole(market.small + market.medium)}</strong> empresas precisam fazer SIPAT aqui: {whole(market.small)} pequenas e {whole(market.medium)} médias.
    </p>}
  </div>;
}
