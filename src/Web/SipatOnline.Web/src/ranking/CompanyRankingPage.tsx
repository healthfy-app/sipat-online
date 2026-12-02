import { ChevronDown, ChevronLeft, ChevronRight, FileSpreadsheet, Gamepad2, Search, Star, ThumbsDown, ThumbsUp, Trophy, Users, type LucideIcon } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import {
  getCompanyGameMetrics, getCompanyRanking, getCompanyRegistry, getRankingSettings, saveRankingSettings,
  type CompanyRanking, type CompanyRankingGroup, type CompanyRegistry, type GameMetric, type Place, type RankingPeriod, type RankingSettings,
} from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { CountUp } from '@/components/ui/count-up';
import { Field, Switch } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { gameTypeOptions } from '@/gamificationGames';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import { useUnitScope } from '@/trainings/unitScope';

const pageSize = 50;
const whole = (value: number) => value.toLocaleString('pt-BR');
const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;
const percent = (part: number, total: number) => (total > 0 ? Math.round(part / total * 100) : 0);
const message = (failure: unknown, fallback: string) => (failure instanceof Error ? failure.message : fallback);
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
  const [view, setView] = useState<View>('people');
  const [data, setData] = useState<CompanyRanking | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [notice, setNotice] = useState('');
  const [exporting, setExporting] = useState(false);

  useEffect(() => { getCompanyRegistry().then(loaded => setRegistry(Array.isArray(loaded?.sectors) ? loaded : null), () => setRegistry(null)); }, []);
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
  useEffect(() => { setPage(0); }, [place, sectorId, period]);

  const asked = useRef(0);
  const load = useCallback(() => {
    const turn = ++asked.current;
    setLoading(true); setError('');
    getCompanyRanking({ place, sectorId: sectorId || null, period, q: search, skip: page * pageSize, take: pageSize }).then(
      loaded => { if (turn === asked.current) { setData(loaded); setLoading(false); } },
      (failure: unknown) => { if (turn === asked.current) { setError(message(failure, 'Não foi possível carregar o ranking.')); setLoading(false); } });
  }, [place, sectorId, period, search, page]);
  useEffect(() => { load(); }, [load]);

  async function exportSheet() {
    setExporting(true); setNotice('');
    try {
      // every person in order, a page at a time
      const people: CompanyRanking['people'] = [];
      for (let skip = 0, total = 1; skip < total; skip += 200) {
        const part = await getCompanyRanking({ place, sectorId: sectorId || null, period, skip, take: 200 });
        people.push(...part.people); total = part.found;
      }
      const cell = (value: string | number | null) => `"${String(value ?? '').replaceAll('"', '""')}"`;
      const lines = [['Posição', 'Colaborador', 'Unidade', 'Setor', 'Jogos', 'Estrelas', 'Pontos'].map(cell).join(';'),
        ...people.map(person => [person.position, person.name, person.unit, person.sector, person.games, person.stars, person.points].map(cell).join(';'))];
      const link = document.createElement('a');
      // the mark at the start makes Excel read the accents
      link.href = URL.createObjectURL(new Blob([`﻿${lines.join('\r\n')}`], { type: 'text/csv;charset=utf-8' }));
      link.download = `ranking-dos-jogos-${new Date().toISOString().slice(0, 10)}.csv`;
      link.click();
      URL.revokeObjectURL(link.href);
      setNotice(`Planilha baixada com ${plural(people.length, 'pessoa', 'pessoas')}.`);
    } catch (failure) {
      setNotice(message(failure, 'Não foi possível gerar a planilha.'));
    } finally { setExporting(false); }
  }

  const pages = data ? Math.max(1, Math.ceil(data.found / pageSize)) : 1;
  return <div className="page-content">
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
      {!data && loading && <LoadingState className="list-state">Carregando o ranking...</LoadingState>}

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
                : <Panel className={cn('transition-opacity', loading && 'opacity-60')}>
                  <table className="m-0 w-full min-w-[40rem] border-collapse text-sm">
                    <thead><tr className="text-left text-[0.6875rem] font-semibold tracking-[0.06em] text-muted-foreground uppercase [&>th]:px-4 [&>th]:py-2.5">
                      <th scope="col">Posição</th><th scope="col">Colaborador</th><th scope="col">Unidade</th><th scope="col">Setor</th>
                      <th className="text-right" scope="col">Jogos</th><th className="text-right" scope="col">Estrelas</th><th className="text-right" scope="col">Pontos</th>
                    </tr></thead>
                    <tbody>
                      {data.people.map(person => <tr className="border-t border-border transition-colors hover:bg-muted/60 [&>td]:px-4 [&>td]:py-2.5" key={person.id}>
                        <td><Place position={person.position} /></td>
                        <td className="font-semibold">{person.name}</td>
                        <td className="text-muted-foreground">{person.unit ?? '—'}</td>
                        <td className="text-muted-foreground">{person.sector ?? '—'}</td>
                        <td className="text-right tabular-nums">{person.games}</td>
                        <td className="text-right tabular-nums">{person.stars}</td>
                        <td className="text-right font-semibold tabular-nums">{whole(person.points)}</td>
                      </tr>)}
                    </tbody>
                  </table>
                </Panel>}
            {data.found > 0 && <div className="flex flex-wrap items-center justify-between gap-3 text-sm text-muted-foreground">
              <span aria-live="polite">
                {whole(page * pageSize + 1)}–{whole(Math.min(data.found, (page + 1) * pageSize))} de {whole(data.found)} · {plural(Math.max(0, data.participants - data.players), 'colaborador ainda não jogou', 'colaboradores ainda não jogaram')}
              </span>
              {pages > 1 && <span className="flex items-center gap-2">
                <Button aria-label="Página anterior" disabled={page === 0 || loading} onClick={() => setPage(page - 1)} size="icon" variant="outline"><ChevronLeft /></Button>
                <span className="tabular-nums">{page + 1} de {pages}</span>
                <Button aria-label="Próxima página" disabled={page >= pages - 1 || loading} onClick={() => setPage(page + 1)} size="icon" variant="outline"><ChevronRight /></Button>
              </span>}
            </div>}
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
  </div>;
}

function Panel({ className, children }: { className?: string; children: ReactNode }) {
  return <div className={cn('overflow-x-auto rounded-lg bg-card shadow-card', className)}>{children}</div>;
}

function Summary({ icon: Icon, label, value, suffix = '', note }: { icon: LucideIcon; label: string; value: number; suffix?: string; note: string }) {
  return <article className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
    <span className="flex items-center gap-2 text-[0.8125rem] font-medium text-muted-foreground"><Icon aria-hidden="true" className="size-4 text-primary" />{label}</span>
    <strong className="text-[1.75rem] leading-tight font-semibold tracking-tight tabular-nums"><CountUp value={value} />{suffix}</strong>
    <span className="text-xs text-muted-foreground">{note}</span>
  </article>;
}

/** The place in the ranking; the first three wear a medal. */
function Place({ position }: { position: number }) {
  const medal = position === 1 ? 'bg-signal text-forest' : position === 2 ? 'bg-[#dfe6e3] text-foreground' : position === 3 ? 'bg-[#f1d9c2] text-[#6b3c12]' : '';
  return <span className={cn('inline-grid min-w-8 place-items-center rounded-full px-2 py-0.5 text-sm font-semibold tabular-nums', medal || 'text-muted-foreground')}>{position}º</span>;
}

function Groups({ groups, kind, showWithin = false, highlight }: { groups: CompanyRankingGroup[]; kind: string; showWithin?: boolean; highlight?: string | null }) {
  const best = Math.max(1, ...groups.map(group => group.average));
  if (groups.length === 0) return <EmptyState description="Coloque os colaboradores em unidades e setores para ver esta disputa." title={`Nenhum ${kind.toLowerCase()} com pessoas`} />;
  return <>
    <Panel>
      <table className="m-0 w-full min-w-[38rem] border-collapse text-sm">
        <thead><tr className="text-left text-[0.6875rem] font-semibold tracking-[0.06em] text-muted-foreground uppercase [&>th]:px-4 [&>th]:py-2.5">
          <th scope="col">Posição</th><th scope="col">{kind}</th>{showWithin && <th scope="col">Unidade</th>}
          <th className="text-right" scope="col">Pessoas</th><th className="text-right" scope="col">Jogaram</th>
          <th className="text-right" scope="col">Total de pontos</th><th className="w-52" scope="col">Média por pessoa</th>
        </tr></thead>
        <tbody>
          {groups.map(group => <tr className={cn('border-t border-border [&>td]:px-4 [&>td]:py-2.5', highlight && group.unitId === highlight && 'bg-accent')} key={`${group.unitId}-${group.sectorId}`}>
            <td><Place position={group.position} /></td>
            <td className="font-semibold">{group.name}</td>
            {showWithin && <td className="text-muted-foreground">{group.within ?? '—'}</td>}
            <td className="text-right tabular-nums">{whole(group.members)}</td>
            <td className="text-right tabular-nums">{whole(group.players)} <span className="text-muted-foreground">({percent(group.players, group.members)}%)</span></td>
            <td className="text-right tabular-nums">{whole(group.points)}</td>
            <td>
              <span className="flex items-center gap-2.5">
                <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary transition-[width] duration-700 ease-out-soft" style={{ width: `${Math.max(2, percent(group.average, best))}%` }} /></span>
                <strong className="w-14 text-right tabular-nums">{whole(group.average)}</strong>
              </span>
            </td>
          </tr>)}
        </tbody>
      </table>
    </Panel>
    <p className="m-0 text-sm text-muted-foreground">A posição usa a média de pontos por pessoa, contando todos os colaboradores, para um grupo pequeno disputar de igual com um grande.</p>
  </>;
}

// ── How each game and each question went ─────────────────────────────────────

function Games({ place, sectorId }: { place: Place; sectorId: string | null }) {
  const [games, setGames] = useState<GameMetric[] | null>(null);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<string | null>(null);
  useEffect(() => {
    let current = true;
    setGames(null); setError('');
    getCompanyGameMetrics(place, sectorId).then(
      loaded => { if (current) setGames(loaded); },
      (failure: unknown) => { if (current) setError(message(failure, 'Não foi possível carregar os jogos.')); });
    return () => { current = false; };
  }, [place, sectorId]);

  if (error) return <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>;
  if (!games) return <LoadingState className="list-state">Carregando os jogos...</LoadingState>;
  if (games.length === 0) return <EmptyState description="Quando os participantes concluírem jogos, aparece aqui como cada jogo e cada pergunta foi." title="Nenhum jogo concluído ainda" />;
  return <ul className="m-0 grid list-none gap-3 p-0">
    {games.map(game => {
      const expanded = open === game.id;
      const voted = game.likes + game.dislikes;
      const asked = game.questions.filter(question => question.answered > 0);
      const right = asked.length ? Math.round(asked.reduce((sum, question) => sum + percent(question.correct, question.answered), 0) / asked.length) : null;
      return <li className="overflow-hidden rounded-lg bg-card shadow-card" key={game.id}>
        <button aria-expanded={expanded} className="m-0 flex w-full cursor-pointer flex-wrap items-center gap-x-5 gap-y-2 border-0 bg-transparent px-5 py-4 text-left transition-colors hover:bg-muted/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring"
          disabled={game.questions.length === 0} onClick={() => setOpen(expanded ? null : game.id)} type="button">
          <span className="grid min-w-0 flex-[1_1_16rem] gap-1">
            <strong className="flex min-w-0 flex-wrap items-center gap-2 text-[0.9375rem] font-semibold text-foreground">
              <span className="[overflow-wrap:anywhere]">{game.title}</span>
              {game.countsForRanking && <Badge variant="warning"><Trophy aria-hidden="true" />Vale para o ranking</Badge>}
            </strong>
            <span className="text-[0.8125rem] text-muted-foreground">
              {gameTypeOptions.find(option => option.value === game.gameType)?.label ?? 'Jogo'} · {plural(game.players, 'pessoa jogou', 'pessoas jogaram')}
            </span>
          </span>
          <Figure label="Estrelas"><Star aria-hidden="true" className="size-4 text-[#f5b301]" fill="currentColor" />{game.averageStars.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })}</Figure>
          <Figure label="Pontos">{whole(game.averagePoints)}</Figure>
          <Figure label="Acertos">{right === null ? '—' : `${right}%`}</Figure>
          <Figure label={voted ? `${plural(voted, 'opinião', 'opiniões')}` : 'Sem opiniões'}>
            <ThumbsUp aria-hidden="true" className="size-4 text-success" />{voted ? `${percent(game.likes, voted)}%` : '—'}
            {game.dislikes > 0 && <span className="ml-1 inline-flex items-center gap-1 text-[0.8125rem] font-medium text-muted-foreground"><ThumbsDown aria-hidden="true" className="size-3.5" />{game.dislikes}</span>}
          </Figure>
          {game.questions.length > 0 && <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />}
        </button>
        {expanded && <ol className="m-0 grid list-none gap-4 border-t border-border bg-muted/40 p-5">
          {game.questions.map(question => <Question key={question.index} question={question} />)}
        </ol>}
      </li>;
    })}
  </ul>;
}

function Figure({ label, children }: { label: string; children: ReactNode }) {
  return <span className="grid min-w-20 gap-0.5">
    <span className="flex items-center gap-1 text-base font-semibold tabular-nums text-foreground">{children}</span>
    <span className="text-xs text-muted-foreground">{label}</span>
  </span>;
}

function Question({ question }: { question: GameMetric['questions'][number] }) {
  const rate = percent(question.correct, question.answered);
  const tone = question.answered === 0 ? 'text-muted-foreground' : rate >= 80 ? 'text-success' : rate >= 50 ? 'text-warning' : 'text-destructive';
  return <li className="grid gap-2.5 rounded-lg bg-card p-4 shadow-card">
    <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-1">
      <p className="m-0 min-w-0 flex-[1_1_18rem] text-sm font-semibold text-foreground [overflow-wrap:anywhere]">{question.index + 1}. {question.text}</p>
      <p className={cn('m-0 text-sm font-semibold tabular-nums', tone)}>
        {question.answered === 0 ? 'Ninguém respondeu ainda' : `${rate}% acertaram de primeira (${whole(question.correct)} de ${whole(question.answered)})`}
      </p>
    </div>
    <ul className="m-0 grid list-none gap-1.5 p-0">
      {question.options.map((option, index) => {
        const share = percent(option.count, question.answered);
        return <li className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-3 gap-y-1 text-[0.8125rem]" key={index}>
          <span className={cn('min-w-0 [overflow-wrap:anywhere]', option.correct ? 'font-semibold text-success' : 'text-muted-foreground')}>
            {option.text}{option.correct && ' (correta)'}
          </span>
          <span className="tabular-nums text-muted-foreground">{whole(option.count)} · {share}%</span>
          <span aria-hidden="true" className="col-span-2 h-1.5 overflow-hidden rounded-full bg-muted">
            <span className={cn('block h-full rounded-full transition-[width] duration-700 ease-out-soft', option.correct ? 'bg-success' : 'bg-[#b8c5c0]')} style={{ width: `${share}%` }} />
          </span>
        </li>;
      })}
    </ul>
  </li>;
}

// ── What the participants see ────────────────────────────────────────────────

function SettingsPanel({ readOnly }: { readOnly: boolean }) {
  const [saved, setSaved] = useState<RankingSettings | null>(null);
  const [draft, setDraft] = useState<RankingSettings | null>(null);
  const [state, setState] = useState<{ busy: boolean; note: string; failed: boolean }>({ busy: false, note: '', failed: false });
  useEffect(() => { getRankingSettings().then(loaded => { setSaved(loaded); setDraft(loaded); }, () => undefined); }, []);
  if (!draft || !saved) return null;
  const change = (patch: Partial<RankingSettings>) => { setDraft({ ...draft, ...patch }); setState({ busy: false, note: '', failed: false }); };
  const dirty = JSON.stringify({ ...draft, prize: draft.prize?.trim() || null }) !== JSON.stringify({ ...saved, prize: saved.prize?.trim() || null });
  const save = async () => {
    setState({ busy: true, note: '', failed: false });
    try {
      const next = await saveRankingSettings({ ...draft, prize: draft.prize?.trim() || null });
      setSaved(next); setDraft(next); setState({ busy: false, note: 'Salvo. Os participantes já veem assim.', failed: false });
    } catch (failure) { setState({ busy: false, note: message(failure, 'Não foi possível salvar.'), failed: true }); }
  };
  return <section aria-labelledby="ranking-settings-title" className="grid gap-4 rounded-lg bg-card p-5 shadow-card">
    <div className="grid gap-1">
      <h2 className="m-0 text-base font-semibold" id="ranking-settings-title">O que o participante vê</h2>
      <p className="m-0 text-sm text-muted-foreground">O ranking aparece no cartão de boas-vindas dos treinamentos e abre numa tela própria.</p>
    </div>
    <div className="grid gap-3 lg:grid-cols-3">
      <Switch checked={draft.visible} description="Fechado, os pontos continuam sendo contados." disabled={readOnly} id="ranking-visible" label="Mostrar o ranking aos participantes" onChange={event => change({ visible: event.target.checked })} />
      <Switch checked={draft.showGroups} description="A disputa pela média de pontos por pessoa." disabled={readOnly || !draft.visible} id="ranking-groups" label="Mostrar setores e unidades" onChange={event => change({ showGroups: event.target.checked })} />
      <Switch checked={draft.firstNameOnly} description="Cada um vê o próprio nome completo." disabled={readOnly || !draft.visible} id="ranking-first-name" label="Mostrar só o primeiro nome dos colegas" onChange={event => change({ firstNameOnly: event.target.checked })} />
    </div>
    <Field hint="Opcional. Aparece na tela do ranking, até 200 letras." htmlFor="ranking-prize" label="Recado sobre o prêmio">
      <Input disabled={readOnly} id="ranking-prize" maxLength={200} onChange={event => change({ prize: event.target.value })} placeholder="Ex.: Os 3 primeiros ganham um kit na sexta-feira." value={draft.prize ?? ''} />
    </Field>
    {!readOnly && <div className="flex flex-wrap items-center gap-3">
      <Button disabled={!dirty || state.busy} onClick={() => void save()}>{state.busy ? 'Salvando...' : 'Salvar'}</Button>
      {state.note && <p className={cn('m-0 text-sm', state.failed ? 'font-medium text-destructive' : 'text-muted-foreground')} role={state.failed ? 'alert' : 'status'}>{state.note}</p>}
    </div>}
  </section>;
}
