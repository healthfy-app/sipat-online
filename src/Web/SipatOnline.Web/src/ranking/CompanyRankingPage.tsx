import { FileSpreadsheet, Gamepad2, Search, Star, Trophy, Users } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { getCompanyRanking, type CompanyRanking, type CompanyRegistry, type RankingPeriod } from '@/api';
import { companyRegistry } from '@/collaborators/companyPeople';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader, PageContent } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import LoadingState from '@/LoadingState';
import { usePlaceReset, useUnitScope } from '@/trainings/unitScope';
import { exportRanking } from './exportRanking';
import Games from './RankingGames';
import Groups from './RankingGroups';
import RankingPeopleTable from './RankingPeopleTable';
import SettingsPanel from './RankingSettingsPanel';
import Summary from './RankingSummary';
import { percent } from './companyRankingText';
import { plural, whole } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

const periods: { value: RankingPeriod; label: string }[] = [
  { value: 'all', label: 'Todo o período' }, { value: 'week', label: 'Últimos 7 dias' }, { value: 'today', label: 'Hoje' },
];

type View = 'people' | 'sectors' | 'units' | 'games';

/**
 * The games ranking as the company sees it: its numbers, the people in order (a page at a time, so a company of
 * thousands opens at once), the sectors and the units, how each game and each of its questions went, and what the
 * participants are let to see. It follows the unit chosen at the top of the menu.
 */
export default function CompanyRankingPage({ readOnly = false }: { readOnly?: boolean }) {
  const { place, unitId, unit, unplaced } = useUnitScope();
  const [sectorId, setSectorId] = useState('');
  const [period, setPeriod] = useState<RankingPeriod>('all');
  const [query, setQuery] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const [view, setView] = useState<View>('people');
  const [data, setData] = useState<CompanyRanking | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [notice, setNotice] = useState('');
  const [exporting, setExporting] = useState(false);

  useEffect(() => { companyRegistry().then(loaded => setRegistry(Array.isArray(loaded?.sectors) ? loaded : null), () => setRegistry(null)); }, []);
  // the sectors of the unit chosen at the top, or every sector of the company
  const sectors = useMemo(() => {
    const all = (registry?.sectors ?? []).filter(sector => sector.isActive);
    if (!unitId || !registry?.unitSectors) return all;
    const inUnit = new Set(registry.unitSectors.filter(link => link.unitId === unitId).map(link => link.sectorId));
    return all.filter(sector => inUnit.has(sector.id));
  }, [registry, unitId]);
  useEffect(() => { if (sectorId && registry && !sectors.some(sector => sector.id === sectorId)) setSectorId(''); }, [sectors, sectorId, registry]);

  // typing searches a moment after it stops, on the server
  useEffect(() => {
    const timer = window.setTimeout(() => { setSearch(query.trim()); setPage(0); }, 300);
    return () => window.clearTimeout(timer);
  }, [query]);
  usePlaceReset(() => setPage(0), [sectorId, period]);

  const asked = useRef(0);
  const load = useCallback(() => {
    const turn = ++asked.current;
    setLoading(true); setError('');
    getCompanyRanking({ place, sectorId: sectorId || null, period, q: search, skip: page * size, take: size }).then(
      loaded => { if (turn === asked.current) { setData(loaded); setLoading(false); } },
      (failure: unknown) => { if (turn === asked.current) { setError(getErrorMessage(failure, 'Não foi possível carregar o ranking.')); setLoading(false); } });
  }, [place, sectorId, period, search, page, size]);
  useEffect(() => { load(); }, [load]);

  async function exportSheet() {
    setExporting(true); setNotice('');
    try {
      const people = await exportRanking({ place, sectorId: sectorId || null, period });
      setNotice(`Planilha baixada com ${plural(people, 'pessoa', 'pessoas')}.`);
    } catch (failure) {
      setNotice(getErrorMessage(failure, 'Não foi possível gerar a planilha.'));
    } finally { setExporting(false); }
  }

  return <PageContent>
    <Page>
      <PageHeader
        actions={<>
          <Button disabled={loading} onClick={load} variant="outline">Atualizar</Button>
          <Button disabled={!data || data.players === 0 || exporting} onClick={() => void exportSheet()} variant="outline">
            <FileSpreadsheet />{exporting ? 'Gerando...' : 'Baixar planilha'}
          </Button>
        </>}
        description={`Os pontos dos jogos marcados com "Vale para o ranking"${unit ? `, só da unidade ${unit.name}` : unplaced ? ', só de quem está sem unidade' : ''}.`}
        eyebrow="GESTÃO DA EMPRESA"
        title="Ranking dos jogos"
      />

      <div className="flex flex-wrap items-end gap-3">
        {sectors.length > 0 && <Field className="min-w-48 flex-1 sm:max-w-xs" htmlFor="ranking-sector" label="Setor">
          <NativeSelect id="ranking-sector" onChange={event => setSectorId(event.target.value)} value={sectorId}>
            <option value="">Todos os setores</option>
            {sectors.map(sector => <option key={sector.id} value={sector.id}>{sector.name}</option>)}
          </NativeSelect>
        </Field>}
        <Field className="min-w-48 flex-1 sm:max-w-xs" htmlFor="ranking-period" label="Período">
          <NativeSelect id="ranking-period" onChange={event => setPeriod(event.target.value as RankingPeriod)} value={period}>
            {periods.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
          </NativeSelect>
        </Field>
      </div>

      {notice && <p aria-live="polite" className="m-0 text-sm text-muted-foreground" role="status">{notice}</p>}
      {error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
        <p className="m-0 text-sm font-medium text-destructive">{error}</p>
        <Button onClick={load} size="sm" variant="outline">Tentar novamente</Button>
      </div>}
      {!data && loading && <LoadingState>Carregando o ranking...</LoadingState>}

      {data && <>
        <section aria-label="Números do ranking" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,13.5rem),1fr))] gap-4">
          <Summary icon={Users} label="Já jogaram" note={`${whole(data.players)} de ${plural(data.participants, 'colaborador', 'colaboradores')}`} value={percent(data.players, data.participants)} suffix="%" />
          <Summary icon={Gamepad2} label="Jogos concluídos" note="Nos jogos que valem para o ranking" value={data.games} />
          <Summary icon={Trophy} label="Pontos por pessoa" note="Média, contando quem não jogou" value={data.participants ? Math.round(data.points / data.participants) : 0} />
          <Summary icon={Star} label="Estrelas" note="Somando todos os participantes" value={data.stars} />
        </section>

        <Tabs onValueChange={value => setView(value as View)} value={view}>
          <TabsList aria-label="O que ver do ranking">
            <TabsTrigger value="people">Pessoas <TabCount>{whole(data.players)}</TabCount></TabsTrigger>
            {data.sectors.length > 0 && <TabsTrigger value="sectors">Setores <TabCount>{data.sectors.length}</TabCount></TabsTrigger>}
            {data.units.length > 0 && <TabsTrigger value="units">Unidades <TabCount>{data.units.length}</TabCount></TabsTrigger>}
            <TabsTrigger value="games">Jogos e perguntas</TabsTrigger>
          </TabsList>

          <TabsContent value="people">
            <label className="relative flex min-w-0 items-center text-muted-foreground sm:max-w-md">
              <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
              <Input aria-label="Buscar colaborador" className="pl-9" onChange={event => setQuery(event.target.value)} placeholder="Buscar colaborador por nome" type="search" value={query} />
            </label>
            {data.players === 0
              ? <EmptyState description='Assim que alguém concluir um jogo marcado com "Vale para o ranking", a classificação aparece aqui.' title="Ninguém pontuou ainda" />
              : data.people.length === 0
                ? <EmptyState title="Ninguém com esse nome no ranking." />
                : <RankingPeopleTable loading={loading} people={data.people} />}
            {data.found > 0 && <Pagination busy={loading} label="Paginação do ranking" onPage={setPage} onSize={setSize} page={page} size={size} total={data.found}
              note={plural(Math.max(0, data.participants - data.players), 'colaborador ainda não jogou', 'colaboradores ainda não jogaram')} />}
          </TabsContent>

          <TabsContent value="sectors">
            <Groups groups={sectorId ? data.sectors.filter(group => group.sectorId === sectorId) : data.sectors} kind="Setor" showWithin={!unitId} />
          </TabsContent>
          <TabsContent value="units">
            <Groups groups={data.units} highlight={unitId} kind="Unidade" />
          </TabsContent>
          <TabsContent value="games">
            {view === 'games' && <Games place={place} sectorId={sectorId || null} />}
          </TabsContent>
        </Tabs>

        <SettingsPanel readOnly={readOnly} />
      </>}
    </Page>
  </PageContent>;
}
