import { useState } from 'react';
import type { LastLetter, MarketCompany, PlaceDraft, PlatformCompanyOverview, UnitPlace } from '@/api';
import { Switch } from '@/components/ui/field';
import LoadingState from '@/components/LoadingState';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { BrazilMap, type CitySpot } from './BrazilMap';
import type { City } from './cities';
import { CityCard } from './CityCard';
import { CityDialog } from './CityDialog';
import { ClientsByState, ClientsHere, WithoutCity } from './ClientLists';
import { ClientRow } from './ClientRow';
import { LetterDialog, type LetterTarget } from './LetterDialog';
import { MapHeader, type Layer } from './MapHeader';
import { MapLegend } from './MapLegend';
import { describeFor, mapHint, toneFor, viewOf } from './mapView';
import { MarketCompanies } from './MarketCompanies';
import { MarketCompanyDialog } from './MarketCompanyDialog';
import { MarketFilters } from './MarketFilters';
import { MarketBelow } from './MarketBelow';
import { MarketSummary } from './MarketPanels';
import { Sources } from './Sources';
import { useMapData } from './useMapData';
import { useMapPlaces } from './useMapPlaces';

const none: CitySpot[] = [];

/**
 * Where the companies are. The map shows Brazil with a circle on every city that has a company; a state opens when it
 * is chosen, on the map or in the list beside it, and the list then shows the companies of that state. A company is on
 * the map once the operation says its city, or the city of each of its units, here. Demonstration companies stay out unless asked for. The other layer
 * paints the states by their market: the small and medium establishments for every hundred thousand who live there, with the clients'
 * circles over it, so a strong state with no circle is market still to reach. Every number says where it comes from.
 * The market is the establishments the NR-5 obliges to keep a CIPA, counted by the risk grade of each activity; with a
 * state open, each city of it shows how many it has. On that layer the companies the operation wrote down as market are yellow circles on the map, each with its contact and its
 * reference in the list beside it.
 */
export function MapTab() {
  const [writing, setWriting] = useState<LetterTarget | null>(null);
  const [adding, setAdding] = useState(false);
  const [focus, setFocus] = useState<string | null>(null);
  const [chosen, setChosen] = useState<number | null>(null);
  const [demos, setDemos] = useState(false);
  const [layer, setLayer] = useState<Layer>('clientes');
  const [placing, setPlacing] = useState<{ company: PlatformCompanyOverview; unit: UnitPlace | null } | null>(null);
  const [notice, setNotice] = useState('');
  const atMarket = layer === 'mercado';
  const data = useMapData(atMarket);
  const { companies, units, cities, prospects, filter, setFilter, version, letters, chatAddress, finance, cityMarket, error, retry } = data;
  const places = useMapPlaces(data, demos);
  const { byCode, placed, missing, spots, rings, discs, perState, onMap } = places;

  if (error) return <ErrorNote retry={retry}>{error}</ErrorNote>;
  if (!companies || !cities) return <LoadingState>Carregando o mapa...</LoadingState>;

  const { state, ranked, most, byMarket, clients, here, stateCode, chosenCity, chosenMarket, topCities } = viewOf(places, { cities, cityMarket, focus, chosen });
  const added = (company: MarketCompany, city: City) => {
    data.marketAdded();
    setAdding(false);
    setNotice(`${company.name} está na lista para prospectar, em ${city.name}, ${city.uf}.`);
    setFocus(city.uf); setChosen(city.code);
  };
  const removed = (company: MarketCompany) => { data.countCity(company.cityCode, -1); setNotice(`${company.name} saiu da lista para prospectar.`); };
  const sent = (letter: LastLetter) => {
    data.letterSent(letter);
    setNotice(letter.channel === 'email' ? `E-mail para a ${writing?.name}, em ${letter.to}: sai em instantes.` : `WhatsApp da ${writing?.name} aberto com a mensagem pronta.`);
    setWriting(null);
  };
  const saved = (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null, spot: PlaceDraft) => {
    data.placeSaved(company, unit, spot);
    setPlacing(null);
    const who = unit ? `A unidade ${unit.name} da ${company.name}` : company.name;
    setNotice(city ? `${who} está em ${city.name}, ${city.uf}.` : `${who} saiu do mapa.`);
    if (city) { setFocus(city.uf); setChosen(city.code); }
  };
  const card = ({ code, name, uf }: CitySpot) => <CityCard clients={placed.filter(item => item.city.code === code)} finance={finance} market={atMarket ? cityMarket?.get(code) ?? null : null}
    name={name} prospects={atMarket ? prospects.get(code) ?? 0 : 0} uf={uf} />;
  // the lists under the map open a place on it, so the page goes back up to show it
  const showMap = () => document.getElementById('map-title')?.scrollIntoView({ block: 'center', behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
  const found = [...prospects.values()].reduce((sum, each) => sum + each, 0);
  const back = () => { setFocus(null); setChosen(null); };
  const row = (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null) => <ClientRow city={city} company={company} key={unit?.id ?? company.id} last={letters.get(company.id)}
    onPlace={() => setPlacing({ company, unit })} onWrite={() => setWriting({ id: company.id, name: company.name, isClient: true, contact: unit?.contact ?? company.contact ?? null })} unit={unit} />;
  const hint = mapHint({ atMarket, state, onMap, cityCount: spots.length, stateCount: ranked.length, perState });

  const clientsHere = state && <ClientsHere city={chosenCity} onWholeState={() => setChosen(null)} places={here} row={row} state={state} />;
  const clientsByState = <ClientsByState most={most} onOpen={setFocus} ranked={ranked} />;
  const withoutCity = missing.length > 0 && <WithoutCity companies={missing} row={row} />;

  return <div className="grid gap-4">
    <DoneNote>{notice}</DoneNote>
    {atMarket && <MarketFilters filter={filter} onChange={setFilter} />}
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1.25fr)_minmax(0,1fr)]">
      <section aria-labelledby="map-title" className="grid gap-3 rounded-lg bg-card px-5 py-4 shadow-card">
        <MapHeader filter={filter} found={found} hint={hint} layer={layer} onBack={back} onFilter={setFilter} onLayer={setLayer} state={state} />
        <BrazilMap card={card} chosen={chosen} className="mx-auto max-w-[640px] lg:max-w-[clamp(22rem,calc(100dvh-26.5rem),640px)]" describe={describeFor(atMarket, perState)} focus={focus} onChoose={setChosen} onFocus={setFocus} density={atMarket ? discs : none} prospects={atMarket ? rings : none} spots={spots} toneOf={toneFor(atMarket, perState, most)} />
        <MapLegend market={atMarket} state={state !== null} />
      </section>

      {atMarket ? <div className="lg:relative lg:self-stretch"><div className="grid gap-4 lg:absolute lg:inset-0 lg:grid-rows-[auto_minmax(0,1fr)]">
        <MarketSummary clients={clients} state={state} />
        <MarketCompanies city={chosen} filter={filter} cityOf={code => byCode.get(code)} letters={letters} onAdd={() => setAdding(true)} onRemoved={removed} onWrite={setWriting} state={stateCode} version={version}
          title={chosenCity ? `Para prospectar em ${chosenCity.name}, ${chosenCity.uf}` : state ? `Para prospectar em ${state.name}` : 'Empresas para prospectar'} />
      </div></div> : <div className="grid gap-4">{state ? clientsHere : clientsByState}{withoutCity}</div>}
    </div>
    {atMarket && <MarketBelow byMarket={byMarket} chosenCity={chosenCity} chosenMarket={chosenMarket} clientsHere={clientsHere} onChooseCity={code => { setChosen(code); showMap(); }}
      onOpenState={uf => { setFocus(uf); showMap(); }} state={state} topCities={topCities} />}
    {atMarket && withoutCity}
    <div className="grid items-stretch gap-4 lg:grid-cols-2">
      <Sources market={atMarket} />
      <Switch checked={demos} description="Elas não são clientes; ficam fora do mapa e das contas." id="map-demos" label="Mostrar empresas de demonstração" onChange={event => setDemos(event.target.checked)} />
    </div>
    {adding && <MarketCompanyDialog cities={cities} onClose={() => setAdding(false)} onSaved={added} />}
    {writing && <LetterDialog chatAddress={chatAddress} key={writing.id} last={letters.get(writing.id)} onClose={() => setWriting(null)} onSent={sent} target={writing} />}
    {placing && <CityDialog cities={cities} company={placing.company} units={units.filter(unit => unit.companyId === placing.company.id)} unit={placing.unit} onClose={() => setPlacing(null)} onSaved={saved} />}
  </div>;
}
