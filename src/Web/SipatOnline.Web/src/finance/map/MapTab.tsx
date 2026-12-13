import { ArrowLeft, MapPin, Pencil } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getPlatformDashboard, listMarketCompanies, type MarketCompany, type PlatformCompanyOverview } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Switch } from '@/components/ui/field';
import { EmptyState } from '@/components/ui/page';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { CompanyName } from '@/companies/CompanyName';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import { plural, whole } from '../format';
import { states, type MapState } from './brazil';
import { BrazilMap, type CitySpot, type Tone } from './BrazilMap';
import { loadCities, place, type City } from './cities';
import { CityDialog } from './CityDialog';
import { market, marketYear } from './market';
import { MarketCompanies } from './MarketCompanies';
import { MarketCompanyDialog } from './MarketCompanyDialog';
import { Sources } from './Sources';

/** What the states are painted by: where the clients are, or how many establishments could hold a SIPAT. */
type Layer = 'clientes' | 'mercado';
const layers: Record<Layer, string> = { clientes: 'Clientes', mercado: 'Mercado' };

const sizeOf = (uf: string) => { const { small, medium } = market[uf] ?? { small: 0, medium: 0 }; return { small, medium, all: small + medium }; };
const country = Object.keys(market).reduce((sum, uf) => { const size = sizeOf(uf); return { small: sum.small + size.small, medium: sum.medium + size.medium, all: sum.all + size.all }; }, { small: 0, medium: 0, all: 0 });
// the market is painted by rank, a quarter of the states in each step: by size São Paulo alone would leave every other state pale
const marketTone = new Map(Object.keys(market).sort((a, b) => sizeOf(a).all - sizeOf(b).all).map((uf, index, list) => [uf, (1 + Math.floor((index / list.length) * 4)) as Tone]));
/** How many clients for every thousand establishments: the share is too small to read as a percentage. */
const reach = (clients: number, all: number) => (all === 0 ? '0' : (clients / all * 1000).toLocaleString('pt-BR', { maximumFractionDigits: 1 }));
const source = `IBGE, CEMPRE ${marketYear}, tabela 9529`;

const companiesText = (count: number) => plural(count, 'empresa', 'empresas');

/**
 * Where the companies are. The map shows Brazil with a circle on every city that has a company; a state opens when it
 * is chosen, on the map or in the list beside it, and the list then shows the companies of that state. A company is on
 * the map once the operation says its city, here. Demonstration companies stay out unless asked for. The other layer
 * paints the states by their market: the small and medium establishments the IBGE counts in each, with the clients'
 * circles over it, so a strong state with no circle is market still to reach. Every number says where it comes from.
 * On that layer the companies the operation wrote down as market are rings on the map, each with its contact and its
 * reference in the list beside it.
 */
export function MapTab() {
  const [companies, setCompanies] = useState<PlatformCompanyOverview[] | null>(null);
  const [cities, setCities] = useState<City[] | null>(null);
  const [prospects, setProspects] = useState<MarketCompany[]>([]);
  const [adding, setAdding] = useState(false);
  const [error, setError] = useState('');
  const [turn, setTurn] = useState(0);
  const [focus, setFocus] = useState<string | null>(null);
  const [chosen, setChosen] = useState<number | null>(null);
  const [demos, setDemos] = useState(false);
  const [layer, setLayer] = useState<Layer>('clientes');
  const [placing, setPlacing] = useState<PlatformCompanyOverview | null>(null);
  const [notice, setNotice] = useState('');

  useEffect(() => {
    let current = true;
    Promise.all([getPlatformDashboard(), loadCities(), listMarketCompanies()]).then(
      ([loaded, list, found]) => { if (current) { setCompanies(loaded); setCities(list); setProspects(found); setError(''); } },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [turn]);

  const byCode = useMemo(() => new Map((cities ?? []).map(city => [city.code, city])), [cities]);
  const counted = useMemo(() => (companies ?? []).filter(company => demos || !company.isDemo), [companies, demos]);
  const placed = useMemo(() => counted.flatMap(company => {
    const city = company.cityCode ? byCode.get(company.cityCode) : undefined;
    return city ? [{ company, city }] : [];
  }), [counted, byCode]);
  const missing = useMemo(() => counted.filter(company => !company.cityCode || !byCode.has(company.cityCode))
    .sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.name.localeCompare(b.name, 'pt-BR')), [counted, byCode]);
  const spots = useMemo(() => {
    const found = new Map<number, CitySpot>();
    for (const { city } of placed) {
      const spot = found.get(city.code);
      if (spot) spot.count++; else found.set(city.code, { code: city.code, name: city.name, uf: city.uf, ...place(city), count: 1 });
    }
    return [...found.values()];
  }, [placed]);
  const sought = useMemo(() => prospects.flatMap(company => { const city = byCode.get(company.cityCode); return city ? [{ company, city }] : []; }), [prospects, byCode]);
  const rings = useMemo(() => {
    const found = new Map<number, CitySpot>();
    for (const { city } of sought) {
      const spot = found.get(city.code);
      if (spot) spot.count++; else found.set(city.code, { code: city.code, name: city.name, uf: city.uf, ...place(city), count: 1 });
    }
    return [...found.values()];
  }, [sought]);
  const perState = useMemo(() => {
    const found = new Map<string, number>();
    for (const { city } of placed) found.set(city.uf, (found.get(city.uf) ?? 0) + 1);
    return found;
  }, [placed]);

  if (error) return <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
    <p className="m-0 text-sm font-medium text-destructive">{error}</p>
    <Button onClick={() => { setError(''); setTurn(value => value + 1); }} size="sm" variant="outline">Tentar novamente</Button>
  </div>;
  if (!companies || !cities) return <LoadingState className="list-state">Carregando o mapa...</LoadingState>;

  const state = focus ? states.find(item => item.uf === focus) ?? null : null;
  const ranked = states.map(item => ({ ...item, count: perState.get(item.uf) ?? 0 })).filter(item => item.count > 0).sort((a, b) => b.count - a.count || a.name.localeCompare(b.name, 'pt-BR'));
  const most = ranked[0]?.count ?? 1;
  const atMarket = layer === 'mercado';
  const byMarket = states.map(item => ({ ...item, ...sizeOf(item.uf), count: perState.get(item.uf) ?? 0 })).sort((a, b) => b.all - a.all);
  const size = state ? sizeOf(state.uf) : country;
  const clients = state ? perState.get(state.uf) ?? 0 : placed.length;
  const toneOf = (uf: string): Tone => {
    if (atMarket) return marketTone.get(uf) ?? 0;
    const count = perState.get(uf) ?? 0;
    return count === 0 ? 0 : count / most > 0.66 ? 4 : count / most > 0.33 ? 3 : 2;
  };
  const describe = (item: MapState) => atMarket
    ? `${item.name}: ${whole(sizeOf(item.uf).all)} estabelecimentos de 20 a 499 pessoas (${source}); ${companiesText(perState.get(item.uf) ?? 0)} nossas`
    : `${item.name}: ${(perState.get(item.uf) ?? 0) === 0 ? 'nenhuma empresa' : companiesText(perState.get(item.uf) ?? 0)}`;
  const here = placed.filter(item => item.city.uf === focus && (chosen === null || item.city.code === chosen))
    .sort((a, b) => a.city.name.localeCompare(b.city.name, 'pt-BR') || a.company.name.localeCompare(b.company.name, 'pt-BR'));
  const chosenCity = chosen ? byCode.get(chosen) ?? null : null;
  const soughtHere = sought.filter(item => (!focus || item.city.uf === focus) && (chosen === null || item.city.code === chosen))
    .sort((a, b) => a.city.uf.localeCompare(b.city.uf) || a.city.name.localeCompare(b.city.name, 'pt-BR') || a.company.name.localeCompare(b.company.name, 'pt-BR'));
  const added = (company: MarketCompany, city: City) => {
    setProspects(list => [...list, company]);
    setAdding(false);
    setNotice(`${company.name} está no mapa do mercado, em ${city.name}, ${city.uf}.`);
    setFocus(city.uf); setChosen(city.code);
  };
  const removed = (company: MarketCompany) => { setProspects(list => list.filter(item => item.id !== company.id)); setNotice(`${company.name} saiu do mapa do mercado.`); };
  const saved = (company: PlatformCompanyOverview, city: City | null) => {
    setCompanies(list => (list ?? []).map(item => (item.id === company.id ? { ...item, cityCode: city?.code ?? null } : item)));
    setPlacing(null);
    setNotice(city ? `${company.name} está em ${city.name}, ${city.uf}.` : `${company.name} saiu do mapa.`);
    if (city) { setFocus(city.uf); setChosen(city.code); }
  };
  const back = () => { setFocus(null); setChosen(null); };
  const row = (company: PlatformCompanyOverview, city: City | null) => <li className="flex min-w-0 items-center gap-3 py-2.5" key={company.id}>
    <CompanyAvatar className="size-8 text-xs" logo={company.logoReference} name={company.name} />
    <span className="grid min-w-0 flex-1 gap-0.5">
      <CompanyName company={company} />
      <span className="truncate text-xs text-muted-foreground">
        {city ? `${city.name} · ` : ''}{plural(company.employeeCount, 'pessoa', 'pessoas')}{company.plan ? ` · ${company.plan}` : ''}{company.isActive ? '' : ' · inativa'}
      </span>
    </span>
    {city
      ? <Button aria-label={`Mudar a cidade da ${company.name}`} onClick={() => setPlacing(company)} size="icon" title="Mudar a cidade" variant="ghost"><Pencil aria-hidden="true" /></Button>
      : <Button onClick={() => setPlacing(company)} size="sm" variant="outline"><MapPin aria-hidden="true" />Definir cidade</Button>}
  </li>;

  return <div className="grid gap-4">
    {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
      <section aria-labelledby="map-title" className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
        <div className="flex min-h-9 flex-wrap items-center gap-x-3 gap-y-2">
          {state && <Button aria-label="Voltar ao Brasil" onClick={back} size="icon" title="Voltar ao Brasil" variant="outline"><ArrowLeft aria-hidden="true" /></Button>}
          <div className="grid min-w-0 flex-1">
            <h2 className="m-0 truncate text-base font-semibold" id="map-title">{state ? state.name : 'Brasil'}</h2>
            <p className="m-0 text-xs text-muted-foreground">
              {atMarket
                ? `${whole(size.all)} estabelecimentos de 20 a 499 pessoas · ${companiesText(clients)} nossas`
                : state
                ? `${companiesText(perState.get(state.uf) ?? 0)} neste estado`
                : placed.length === 0 ? 'Nenhuma empresa no mapa ainda' : `${companiesText(placed.length)} em ${plural(spots.length, 'cidade', 'cidades')}, ${plural(ranked.length, 'estado', 'estados')}`}
            </p>
          </div>
          <div aria-label="O que o mapa mostra" className="flex rounded-md bg-muted p-0.5" role="group">
            {(Object.keys(layers) as Layer[]).map(key => <button aria-pressed={layer === key} className={cn('cursor-pointer rounded-[5px] border-0 bg-transparent px-3 py-1 text-[0.8125rem] font-medium text-muted-foreground transition-colors duration-150 hover:text-foreground',
              layer === key && 'bg-card text-foreground shadow-card')} key={key} onClick={() => setLayer(key)} type="button">{layers[key]}</button>)}
          </div>
        </div>
        <BrazilMap chosen={chosen} className="mx-auto max-w-[640px]" describe={describe} focus={focus} onChoose={setChosen} onFocus={setFocus} prospects={atMarket ? rings : []} spots={spots} toneOf={toneOf} />
        <p className="m-0 text-xs text-muted-foreground">
          {atMarket
            ? `Quanto mais forte o verde, mais estabelecimentos de 20 a 499 pessoas o estado tem. Os círculos cheios são as nossas empresas; os anéis, as empresas do mercado que anotamos. Fonte: ${source}.`
            : 'Clique em um estado para aproximar. Cada círculo é uma cidade; o número diz quantas empresas há nela.'}
        </p>
      </section>

      <div className="grid gap-4">
        {atMarket && <section aria-labelledby="map-market" className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 text-base font-semibold" id="map-market">Mercado {state ? `em ${state.name}` : 'no Brasil'}</h2>
          <dl className="m-0 grid grid-cols-2 gap-x-4 gap-y-3 sm:grid-cols-4">
            {[['Pequenas', whole(size.small), '20 a 99 pessoas'], ['Médias', whole(size.medium), '100 a 499 pessoas'], ['Nossas', whole(clients), 'empresas no mapa'], ['Alcance', reach(clients, size.all), 'a cada mil']].map(([label, value, hint]) => <div className="grid gap-0.5" key={label}>
              <dt className="text-xs text-muted-foreground">{label}</dt>
              <dd className="m-0 text-xl font-semibold tabular-nums">{value}</dd>
              <dd className="m-0 text-xs text-muted-foreground">{hint}</dd>
            </div>)}
          </dl>
          <p className="m-0 text-xs leading-relaxed text-muted-foreground">
            Estabelecimentos de empresas com 20 a 499 pessoas ocupadas. Fonte: {source}. A NR-5 pede CIPA, e com ela a SIPAT, a partir de 20 pessoas nas atividades de maior risco e de 51 ou 81 nas demais: este é o mercado mais amplo, não a conta de quem é obrigado.
          </p>
        </section>}
        {atMarket && <MarketCompanies items={soughtHere} onAdd={() => setAdding(true)} onRemoved={removed}
          title={chosenCity ? `Mercado em ${chosenCity.name}, ${chosenCity.uf}` : state ? `Empresas do mercado em ${state.name}` : 'Empresas do mercado'} />}
        {atMarket && !state && <section aria-labelledby="map-ranking" className="grid gap-2 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 text-base font-semibold" id="map-ranking">Estados por mercado</h2>
          <div className="max-h-[24rem] overflow-y-auto pr-1">
            <table className="w-full border-collapse text-sm">
              <thead><tr className="text-left text-xs text-muted-foreground">
                <th className="py-1.5 font-medium" scope="col">Estado</th><th className="py-1.5 text-right font-medium" scope="col">Pequenas</th><th className="py-1.5 text-right font-medium" scope="col">Médias</th><th className="py-1.5 text-right font-medium" scope="col">Nossas</th>
              </tr></thead>
              <tbody>{byMarket.map(item => <tr className="cursor-pointer border-t border-border transition-colors duration-150 hover:bg-muted" key={item.uf} onClick={() => setFocus(item.uf)}>
                <th className="py-1.5 text-left font-medium" scope="row"><button className="cursor-pointer border-0 bg-transparent p-0 text-left font-medium text-foreground hover:underline" onClick={() => setFocus(item.uf)} type="button">{item.name}</button></th>
                <td className="py-1.5 text-right tabular-nums">{whole(item.small)}</td><td className="py-1.5 text-right tabular-nums">{whole(item.medium)}</td>
                <td className={cn('py-1.5 text-right font-semibold tabular-nums', item.count === 0 && 'font-normal text-muted-foreground')}>{item.count}</td>
              </tr>)}</tbody>
            </table>
          </div>
        </section>}
        {state
          ? <section aria-labelledby="map-here" className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="m-0 flex-1 text-base font-semibold" id="map-here">{chosenCity ? `Clientes em ${chosenCity.name}, ${chosenCity.uf}` : `Clientes em ${state.name}`}</h2>
              {chosenCity && <Button onClick={() => setChosen(null)} size="sm" variant="outline">Ver o estado todo</Button>}
            </div>
            {here.length > 0
              ? <ul className="m-0 list-none divide-y divide-border p-0">{here.map(item => row(item.company, item.city))}</ul>
              : <p className="m-0 py-3 text-sm text-muted-foreground">Nenhuma empresa aqui ainda.</p>}
          </section>
          : !atMarket && <section aria-labelledby="map-states" className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
            <h2 className="m-0 text-base font-semibold" id="map-states">Por estado</h2>
            {ranked.length > 0
              ? <ul className="m-0 grid list-none gap-1 p-0">
                {ranked.map(item => <li key={item.uf}>
                  <button className="grid w-full cursor-pointer grid-cols-[minmax(0,9rem)_minmax(0,1fr)_auto] items-center gap-3 rounded-md border-0 bg-transparent px-2 py-1.5 text-left text-sm transition-colors duration-150 hover:bg-muted"
                    onClick={() => setFocus(item.uf)} type="button">
                    <span className="truncate font-medium">{item.name}</span>
                    <span aria-hidden="true" className="h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${Math.max(6, (item.count / most) * 100)}%` }} /></span>
                    <span className="font-semibold tabular-nums">{item.count}</span>
                  </button>
                </li>)}
              </ul>
              : <EmptyState description="Diga a cidade de cada empresa na lista abaixo e ela aparece no mapa." title="Nenhuma empresa no mapa" />}
          </section>}

        {missing.length > 0 && <section aria-labelledby="map-missing" className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 flex items-center gap-2 text-base font-semibold" id="map-missing">Sem cidade<Badge variant="outline">{missing.length}</Badge></h2>
          <p className="m-0 text-xs text-muted-foreground">Estas empresas ainda não estão no mapa.</p>
          <ul className={cn('m-0 list-none divide-y divide-border p-0', missing.length > 8 && 'max-h-[26rem] overflow-y-auto pr-1')}>{missing.map(company => row(company, null))}</ul>
        </section>}

        <Sources market={atMarket} />
        <Switch checked={demos} description="Elas não são clientes; ficam fora do mapa e das contas." id="map-demos" label="Mostrar empresas de demonstração" onChange={event => setDemos(event.target.checked)} />
      </div>
    </div>
    {adding && <MarketCompanyDialog cities={cities} onClose={() => setAdding(false)} onSaved={added} />}
    {placing && <CityDialog cities={cities} company={placing} onClose={() => setPlacing(null)} onSaved={saved} />}
  </div>;
}
