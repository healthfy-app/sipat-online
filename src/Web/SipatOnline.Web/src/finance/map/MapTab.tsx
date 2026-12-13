import { ArrowLeft } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { countMarketCompanies, getFinanceReport, getPlatformDashboard, listLastLetters, listUnitPlaces, type FinanceReport, type LastLetter, type MarketCompany, type PlaceDraft, type PlatformCompanyOverview, type UnitPlace } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Switch } from '@/components/ui/field';
import { EmptyState } from '@/components/ui/page';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import { plural, whole } from '../format';
import { states, type MapState } from './brazil';
import { BrazilMap, type CitySpot, type Tone } from './BrazilMap';
import { loadCities, loadCityMarket, place, type City } from './cities';
import { CityCard } from './CityCard';
import { CityDialog } from './CityDialog';
import { ClientRow } from './ClientRow';
import { LetterDialog, type LetterTarget } from './LetterDialog';
import { citiesOnCountry, country, marketTone, ringsOnCountry, sizeOf } from './marketNumbers';
import { MapLegend } from './MapLegend';
import { MarketCompanies } from './MarketCompanies';
import { MarketCompanyDialog } from './MarketCompanyDialog';
import { companiesByState, placesOf, spotsOf } from './places';
import { Sources } from './Sources';

/** What the states are painted by: where the clients are, or how many establishments could hold a SIPAT. */
type Layer = 'clientes' | 'mercado';
const layers: Record<Layer, string> = { clientes: 'Clientes', mercado: 'Mercado' };

const companiesText = (count: number) => plural(count, 'empresa', 'empresas');

/**
 * Where the companies are. The map shows Brazil with a circle on every city that has a company; a state opens when it
 * is chosen, on the map or in the list beside it, and the list then shows the companies of that state. A company is on
 * the map once the operation says its city, or the city of each of its units, here. Demonstration companies stay out unless asked for. The other layer
 * paints the states by their market: the small and medium establishments the IBGE counts in each, with the clients'
 * circles over it, so a strong state with no circle is market still to reach. Every number says where it comes from.
 * The market is the establishments the NR-5 obliges to keep a CIPA, counted by the risk grade of each activity; with a
 * state open, each city of it shows how many it has. On that layer the companies the operation wrote down as market are rings on the map, each with its contact and its
 * reference in the list beside it.
 */
export function MapTab() {
  const [companies, setCompanies] = useState<PlatformCompanyOverview[] | null>(null);
  const [units, setUnits] = useState<UnitPlace[]>([]);
  const [cities, setCities] = useState<City[] | null>(null);
  // how many each city has, not who: the companies are thousands, and the list reads them a page at a time
  const [prospects, setProspects] = useState<Map<number, number>>(new Map());
  const [version, setVersion] = useState(0);
  const [letters, setLetters] = useState<Map<string, LastLetter>>(new Map());
  const [chatAddress, setChatAddress] = useState('');
  const [writing, setWriting] = useState<LetterTarget | null>(null);
  const [finance, setFinance] = useState<FinanceReport | null>(null);
  const [adding, setAdding] = useState(false);
  const [cityMarket, setCityMarket] = useState<Map<number, { small: number; medium: number }> | null>(null);
  const [error, setError] = useState('');
  const [turn, setTurn] = useState(0);
  const [focus, setFocus] = useState<string | null>(null);
  const [chosen, setChosen] = useState<number | null>(null);
  const [demos, setDemos] = useState(false);
  const [layer, setLayer] = useState<Layer>('clientes');
  const [placing, setPlacing] = useState<{ company: PlatformCompanyOverview; unit: UnitPlace | null } | null>(null);
  const [notice, setNotice] = useState('');

  useEffect(() => {
    let current = true;
    Promise.all([getPlatformDashboard(), loadCities(), countMarketCompanies(), listUnitPlaces(), listLastLetters()]).then(
      ([loaded, list, found, places, book]) => {
        if (!current) return;
        setCompanies(loaded); setUnits(places); setCities(list); setError('');
        setProspects(new Map(found.map(item => [item.cityCode, item.count])));
        setChatAddress(book.chatAddress); setLetters(new Map(book.last.map(letter => [letter.companyId, letter])));
      },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [turn]);

  // the year's sales go in the box of a client's city; without them the map works the same
  useEffect(() => {
    let current = true;
    getFinanceReport().then(report => { if (current) setFinance(report); }, () => undefined);
    return () => { current = false; };
  }, []);

  // the market by city is a file of its own, read the first time the market is looked at
  useEffect(() => {
    if (layer !== 'mercado' || cityMarket) return;
    let current = true;
    loadCityMarket().then(found => { if (current) setCityMarket(found); }, () => undefined);
    return () => { current = false; };
  }, [layer, cityMarket]);

  const byCode = useMemo(() => new Map((cities ?? []).map(city => [city.code, city])), [cities]);
  const counted = useMemo(() => (companies ?? []).filter(company => demos || !company.isDemo), [companies, demos]);
  const placed = useMemo(() => placesOf(counted, units, byCode), [counted, units, byCode]);
  const missing = useMemo(() => { const there = new Set(placed.map(item => item.company.id)); return counted.filter(company => !there.has(company.id))
    .sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.name.localeCompare(b.name, 'pt-BR')); }, [counted, placed]);
  const spots = useMemo(() => spotsOf(placed), [placed]);
  const rings = useMemo(() => [...prospects].flatMap(([code, count]): CitySpot[] => {
    const city = byCode.get(code);
    return city && count > 0 ? [{ code, name: city.name, uf: city.uf, ...place(city), count }] : [];
  }).sort((a, b) => b.count - a.count), [prospects, byCode]);
  const discs = useMemo(() => {
    if (!cityMarket) return [];
    const found: CitySpot[] = [];
    for (const [code, size] of cityMarket) {
      const city = byCode.get(code);
      if (city) found.push({ code, name: city.name, uf: city.uf, ...place(city), count: size.small + size.medium });
    }
    return found.sort((a, b) => b.count - a.count);
  }, [cityMarket, byCode]);
  const perState = useMemo(() => companiesByState(placed), [placed]);
  const onMap = counted.length - missing.length;

  if (error) return <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
    <p className="m-0 text-sm font-medium text-destructive">{error}</p>
    <Button onClick={() => { setError(''); setTurn(value => value + 1); }} size="sm" variant="outline">Tentar novamente</Button>
  </div>;
  if (!companies || !cities) return <LoadingState className="list-state">Carregando o mapa...</LoadingState>;

  const state = focus ? states.find(item => item.uf === focus) ?? null : null;
  const ranked = states.map(item => ({ ...item, count: perState.get(item.uf) ?? 0 })).filter(item => item.count > 0).sort((a, b) => b.count - a.count || a.name.localeCompare(b.name, 'pt-BR'));
  const most = ranked[0]?.count ?? 1;
  const atMarket = layer === 'mercado';
  const byMarket = states.map(item => ({ ...item, ...sizeOf(item.uf), count: perState.get(item.uf) ?? 0 })).sort((a, b) => b.obliged - a.obliged);
  const size = state ? sizeOf(state.uf) : country;
  const clients = state ? perState.get(state.uf) ?? 0 : onMap;
  const toneOf = (uf: string): Tone => {
    if (atMarket) return marketTone.get(uf) ?? 0;
    const count = perState.get(uf) ?? 0;
    return count === 0 ? 0 : count / most > 0.66 ? 4 : count / most > 0.33 ? 3 : 2;
  };
  const describe = (item: MapState) => atMarket
    ? `${item.name}: ${whole(sizeOf(item.uf).obliged)} empresas precisam fazer SIPAT; ${companiesText(perState.get(item.uf) ?? 0)} já clientes`
    : `${item.name}: ${(perState.get(item.uf) ?? 0) === 0 ? 'nenhuma empresa' : companiesText(perState.get(item.uf) ?? 0)}`;
  const here = placed.filter(item => item.city.uf === focus && (chosen === null || item.city.code === chosen))
    .sort((a, b) => a.city.name.localeCompare(b.city.name, 'pt-BR') || a.company.name.localeCompare(b.company.name, 'pt-BR'));
  // a state's cities share the first two digits of their codes
  const stateCode = focus ? Math.floor((cities.find(city => city.uf === focus)?.code ?? 0) / 100_000) || null : null;
  const chosenCity = chosen ? byCode.get(chosen) ?? null : null;
  const chosenMarket = chosen ? cityMarket?.get(chosen) ?? null : null;
  const density = !atMarket ? [] : focus ? discs.filter(disc => disc.uf === focus) : discs.slice(0, citiesOnCountry);
  const topCities = focus ? discs.filter(disc => disc.uf === focus).slice(0, 8) : [];
  const ringsHere = !atMarket ? [] : focus ? rings : rings.slice(0, ringsOnCountry);
  const count = (code: number, by: number) => setProspects(now => new Map(now).set(code, Math.max(0, (now.get(code) ?? 0) + by)));
  const added = (company: MarketCompany, city: City) => {
    count(city.code, 1); setVersion(value => value + 1);
    setAdding(false);
    setNotice(`${company.name} está na lista para prospectar, em ${city.name}, ${city.uf}.`);
    setFocus(city.uf); setChosen(city.code);
  };
  const removed = (company: MarketCompany) => { count(company.cityCode, -1); setNotice(`${company.name} saiu da lista para prospectar.`); };
  const sent = (letter: LastLetter) => {
    setLetters(now => new Map(now).set(letter.companyId, letter));
    setNotice(letter.channel === 'email' ? `E-mail para a ${writing?.name}, em ${letter.to}: sai em instantes.` : `WhatsApp da ${writing?.name} aberto com a mensagem pronta.`);
    setWriting(null);
  };
  const saved = (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null, spot: PlaceDraft) => {
    if (unit) setUnits(list => list.map(item => (item.id === unit.id ? { ...item, ...spot } : item)));
    else setCompanies(list => (list ?? []).map(item => (item.id === company.id ? { ...item, ...spot } : item)));
    setPlacing(null);
    const who = unit ? `A unidade ${unit.name} da ${company.name}` : company.name;
    setNotice(city ? `${who} está em ${city.name}, ${city.uf}.` : `${who} saiu do mapa.`);
    if (city) { setFocus(city.uf); setChosen(city.code); }
  };
  const card = ({ code, name, uf }: CitySpot) => <CityCard clients={placed.filter(item => item.city.code === code)} finance={finance} market={atMarket ? cityMarket?.get(code) ?? null : null}
    name={name} prospects={atMarket ? prospects.get(code) ?? 0 : 0} uf={uf} />;
  const back = () => { setFocus(null); setChosen(null); };
  const row = (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null) => <ClientRow city={city} company={company} key={unit?.id ?? company.id} last={letters.get(company.id)}
    onPlace={() => setPlacing({ company, unit })} onWrite={() => setWriting({ id: company.id, name: company.name, isClient: true, contact: unit?.contact ?? company.contact ?? null })} unit={unit} />;

  return <div className="grid gap-4">
    {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
      <section aria-labelledby="map-title" className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
        <div className="flex min-h-9 flex-wrap items-center gap-x-3 gap-y-2">
          {state && <Button aria-label="Voltar ao Brasil" onClick={back} size="icon" title="Voltar ao Brasil" variant="outline"><ArrowLeft aria-hidden="true" /></Button>}
          <div className="grid min-w-0 flex-1">
            <h2 className="m-0 truncate text-base font-semibold" id="map-title">{state ? state.name : 'Brasil'}</h2>
            <p className="m-0 text-xs text-muted-foreground">
              {atMarket
                ? state ? 'Clique em uma cidade para ver o mercado dela' : 'Clique em um estado para ver as cidades'
                : state
                ? `${companiesText(perState.get(state.uf) ?? 0)} neste estado`
                : onMap === 0 ? 'Nenhuma empresa no mapa ainda' : `${companiesText(onMap)} em ${plural(spots.length, 'cidade', 'cidades')}, ${plural(ranked.length, 'estado', 'estados')}`}
            </p>
          </div>
          <div aria-label="O que o mapa mostra" className="flex rounded-md bg-muted p-0.5" role="group">
            {(Object.keys(layers) as Layer[]).map(key => <button aria-pressed={layer === key} className={cn('cursor-pointer rounded-[5px] border-0 bg-transparent px-3 py-1 text-[0.8125rem] font-medium text-muted-foreground transition-colors duration-150 hover:text-foreground',
              layer === key && 'bg-card text-foreground shadow-card')} key={key} onClick={() => setLayer(key)} type="button">{layers[key]}</button>)}
          </div>
        </div>
        <BrazilMap card={card} chosen={chosen} className="mx-auto max-w-[640px]" describe={describe} focus={focus} onChoose={setChosen} onFocus={setFocus} density={density} prospects={ringsHere} spots={spots} toneOf={toneOf} />
        <MapLegend market={atMarket} />
      </section>

      <div className="grid gap-4">
        {atMarket && <section aria-labelledby="map-market" className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 text-base font-semibold" id="map-market">Mercado {state ? `em ${state.name}` : 'no Brasil'}</h2>
          <p className="m-0 text-sm"><strong className="block text-3xl font-semibold tabular-nums">{whole(size.obliged)}</strong>empresas precisam fazer SIPAT</p>
          <dl className="m-0 grid grid-cols-3 gap-x-4 gap-y-3">
            {[['Pequenas', whole(size.obligedSmall), '20 a 99 pessoas'], ['Médias', whole(size.obligedMedium), '100 a 499 pessoas'], ['Já são clientes', whole(clients), 'no mapa']].map(([label, value, hint]) => <div className="grid gap-0.5" key={label}>
              <dt className="text-xs text-muted-foreground">{label}</dt>
              <dd className="m-0 text-xl font-semibold tabular-nums">{value}</dd>
              <dd className="m-0 text-xs text-muted-foreground">{hint}</dd>
            </div>)}
          </dl>
          {size.top.length > 0 && <p className="m-0 text-sm">
            <span className="text-muted-foreground">Onde mais há: </span>{size.top.map(item => `${item.name} (${whole(item.count)})`).join(' · ')}
          </p>}
          <p className="m-0 text-xs leading-relaxed text-muted-foreground">
            Estimativa com dados do IBGE e das normas de segurança (NR-4 e NR-5). Como a conta é feita está em “Ver referências”.
          </p>
        </section>}
        {atMarket && <MarketCompanies city={chosen} cityOf={code => byCode.get(code)} letters={letters} onAdd={() => setAdding(true)} onRemoved={removed} onWrite={setWriting} state={stateCode} version={version}
          title={chosenCity ? `Para prospectar em ${chosenCity.name}, ${chosenCity.uf}` : state ? `Para prospectar em ${state.name}` : 'Empresas para prospectar'} />}
        {atMarket && chosenCity && chosenMarket && <section aria-labelledby="map-city-market" className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 text-base font-semibold" id="map-city-market">Mercado de {chosenCity.name}, {chosenCity.uf}</h2>
          <p className="m-0 text-sm">Cerca de <strong className="font-semibold">{whole(chosenMarket.small + chosenMarket.medium)}</strong> empresas precisam fazer SIPAT: {whole(chosenMarket.small)} pequenas e {whole(chosenMarket.medium)} médias.</p>
          <p className="m-0 text-xs text-muted-foreground">Estimativa com dados do IBGE.</p>
        </section>}
        {atMarket && state && !chosenCity && topCities.length > 0 && <section aria-labelledby="map-top-cities" className="grid gap-2 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 text-base font-semibold" id="map-top-cities">Cidades com mais mercado em {state.name}</h2>
          <ul className="m-0 grid list-none gap-1 p-0">
            {topCities.map(item => <li key={item.code}>
              <button className="grid w-full cursor-pointer grid-cols-[minmax(0,10rem)_minmax(0,1fr)_auto] items-center gap-3 rounded-md border-0 bg-transparent px-2 py-1.5 text-left text-sm transition-colors duration-150 hover:bg-muted" onClick={() => setChosen(item.code)} type="button">
                <span className="truncate font-medium">{item.name}</span>
                <span aria-hidden="true" className="h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${Math.max(4, (item.count / topCities[0].count) * 100)}%` }} /></span>
                <span className="font-semibold tabular-nums">{whole(item.count)}</span>
              </button>
            </li>)}
          </ul>
          <p className="m-0 text-xs text-muted-foreground">Quantas empresas precisam fazer SIPAT. Estimativa com dados do IBGE.</p>
        </section>}
        {atMarket && !state && <section aria-labelledby="map-ranking" className="grid gap-2 rounded-lg bg-card p-5 shadow-card">
          <h2 className="m-0 text-base font-semibold" id="map-ranking">Estados por mercado</h2>
          <div className="max-h-[24rem] overflow-y-auto pr-1">
            <table className="w-full border-collapse text-sm">
              <thead><tr className="text-left text-xs text-muted-foreground">
                <th className="py-1.5 font-medium" scope="col">Estado</th><th className="py-1.5 text-right font-medium" scope="col">Precisam de SIPAT</th><th className="py-1.5 text-right font-medium" scope="col">Clientes</th>
              </tr></thead>
              <tbody>{byMarket.map(item => <tr className="cursor-pointer border-t border-border transition-colors duration-150 hover:bg-muted" key={item.uf} onClick={() => setFocus(item.uf)}>
                <th className="py-1.5 text-left font-medium" scope="row"><button className="cursor-pointer border-0 bg-transparent p-0 text-left font-medium text-foreground hover:underline" onClick={() => setFocus(item.uf)} type="button">{item.name}</button></th>
                <td className="py-1.5 text-right tabular-nums">{whole(item.obliged)}</td>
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
              ? <ul className="m-0 list-none divide-y divide-border p-0">{here.map(item => row(item.company, item.unit, item.city))}</ul>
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
          <ul className={cn('m-0 list-none divide-y divide-border p-0', missing.length > 8 && 'max-h-[26rem] overflow-y-auto pr-1')}>{missing.map(company => row(company, null, null))}</ul>
        </section>}

        <Sources market={atMarket} />
        <Switch checked={demos} description="Elas não são clientes; ficam fora do mapa e das contas." id="map-demos" label="Mostrar empresas de demonstração" onChange={event => setDemos(event.target.checked)} />
      </div>
    </div>
    {adding && <MarketCompanyDialog cities={cities} onClose={() => setAdding(false)} onSaved={added} />}
    {writing && <LetterDialog chatAddress={chatAddress} key={writing.id} last={letters.get(writing.id)} onClose={() => setWriting(null)} onSent={sent} target={writing} />}
    {placing && <CityDialog cities={cities} company={placing.company} units={units.filter(unit => unit.companyId === placing.company.id)} unit={placing.unit} onClose={() => setPlacing(null)} onSaved={saved} />}
  </div>;
}
