import { FileSpreadsheet } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { type CompanyRankingGroup, type CompanyRegistry, type RankingPeopleColumn, type RankingPeriod } from '@/api';
import { useSort } from '@/components/ui/sort';
import { companyRegistry } from '@/collaborators/companyPeople';
import { personStep } from '@/collaborators/person/personStep';
import { useDrill } from '@/drill/useDrill';
import { Button } from '@/components/ui/button';
import { Page, PageHeader, PageContent } from '@/components/ui/page';
import { usePageSize } from '@/components/ui/pagination';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { usePlaceReset, useUnitScope } from '@/trainings/audience/unitScope';
import { CompanyRankingFilters } from './CompanyRankingFilters';
import { CompanyRankingNumbers } from './CompanyRankingNumbers';
import { CompanyRankingPeople } from './CompanyRankingPeople';
import { RankingDrill } from './drill/RankingDrill';
import { gameKind, gameStep, rankingStep, type RankingNumber } from './drill/rankingSteps';
import { exportRanking } from './exportRanking';
import Games from './RankingGames';
import Groups from './RankingGroups';
import SettingsPanel from './RankingSettingsPanel';
import { useCompanyGames } from './useCompanyGames';
import { useCompanyRanking } from './useCompanyRanking';
import { plural, whole } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';
import { useDebounced } from '@/lib/useDebounced';
import { useResetOn } from '@/lib/useResetOn';

type View = 'people' | 'sectors' | 'units' | 'games';

/**
 * The games ranking as the company sees it: its numbers, the people in order (a page at a time, so a company of
 * thousands opens at once), the sectors and the units, how each game and each of its questions went, and what the
 * participants are let to see. Each number of people opens who they are. It follows the unit chosen at the top of the menu.
 */
export default function CompanyRankingPage({ readOnly = false }: { readOnly?: boolean }) {
  const { place, unitId, unit, unplaced } = useUnitScope();
  const [sectorId, setSectorId] = useState('');
  const [period, setPeriod] = useState<RankingPeriod>('all');
  const [query, setQuery] = useState('');
  const search = useDebounced(query.trim(), 300);
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const [view, setView] = useState<View>('people');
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
  // it opens in the order of the dispute; a title of the table asks the server for another, from the first page
  const order = useSort<RankingPeopleColumn>('position', 'ascending', key => (key === 'games' || key === 'stars' || key === 'points' ? 'descending' : 'ascending'));
  useResetOn([search, order.key, order.direction], () => setPage(0));
  usePlaceReset(() => setPage(0), [sectorId, period]);

  const drill = useDrill();
  const cut = { place, sectorId: sectorId || null, period };
  const games = useCompanyGames(place, cut.sectorId, view === 'games' || drill.steps[0]?.kind === gameKind);
  const openGroup = (number: RankingNumber, group: CompanyRankingGroup) => drill.open(rankingStep(number, group));
  const { data, loading, error, load } = useCompanyRanking({ place, sectorId: sectorId || null, period, q: search, skip: page * size, take: size, sort: order.key, descending: order.direction === 'descending' });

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
          <Button disabled={!data || data.ranked === 0 || exporting} onClick={() => void exportSheet()} variant="outline">
            <FileSpreadsheet />{exporting ? 'Gerando...' : 'Baixar planilha'}
          </Button>
        </>}
        description={`Os pontos dos jogos marcados com "Vale para o ranking"${unit ? `, só da unidade ${unit.name}` : unplaced ? ', só de quem está sem unidade' : ''}.`}
        eyebrow="GESTÃO DA EMPRESA"
        title="Ranking dos jogos"
      />

      <CompanyRankingFilters onPeriod={setPeriod} onSector={setSectorId} period={period} sectorId={sectorId} sectors={sectors} />

      {notice && <p aria-live="polite" className="m-0 text-sm text-muted-foreground" role="status">{notice}</p>}
      <ErrorNote retry={load}>{error}</ErrorNote>
      {!data && loading && <LoadingState>Carregando o ranking...</LoadingState>}

      {data && <>
        <CompanyRankingNumbers data={data} onOpen={number => drill.open(rankingStep(number))} />
        <RankingDrill cut={cut} data={data} drill={drill} games={games.answer} />

        <Tabs onValueChange={value => setView(value as View)} value={view}>
          <TabsList aria-label="O que ver do ranking">
            <TabsTrigger value="people">Pessoas <TabCount>{whole(data.ranked)}</TabCount></TabsTrigger>
            {data.sectors.length > 0 && <TabsTrigger value="sectors">Setores <TabCount>{data.sectors.length}</TabCount></TabsTrigger>}
            {data.units.length > 0 && <TabsTrigger value="units">Unidades <TabCount>{data.units.length}</TabCount></TabsTrigger>}
            <TabsTrigger value="games">Jogos e perguntas</TabsTrigger>
          </TabsList>

          <TabsContent value="people">
            <CompanyRankingPeople data={data} loading={loading} onPage={setPage} onPerson={id => drill.open(personStep(id))} onPointless={() => drill.open(rankingStep('sem-pontos'))}
              onQuery={setQuery} onSize={setSize} page={page} query={query} size={size} sort={order} />
          </TabsContent>

          <TabsContent value="sectors">
            <Groups empty="Nenhum setor com pessoas" groups={sectorId ? data.sectors.filter(group => group.sectorId === sectorId) : data.sectors} kind="Setor" onPeople={openGroup} showWithin={!unitId} />
          </TabsContent>
          <TabsContent value="units">
            <Groups empty="Nenhuma unidade com pessoas" groups={data.units} highlight={unitId} kind="Unidade" onPeople={openGroup} />
          </TabsContent>
          <TabsContent value="games">
            <Games down={games.down} games={games.answer} load={() => void games.load()} onPlayers={id => drill.open(gameStep(id))} />
          </TabsContent>
        </Tabs>

        <SettingsPanel readOnly={readOnly} />
      </>}
    </Page>
  </PageContent>;
}
